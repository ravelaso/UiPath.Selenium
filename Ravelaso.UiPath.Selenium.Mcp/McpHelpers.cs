using System.Text.Json;
using OpenQA.Selenium;
using Ravelaso.UiPath.Selenium.Core;

namespace Ravelaso.UiPath.Selenium.Mcp;

internal static class McpHelpers
{
    public static string ToJson(object value) => JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true });

    private static readonly string[] TestingAttrs = new[]
    {
        "data-testid", "data-test-id", "data-t-id", "data-tid", "data-cy", "data-qa", "data-test",
        "data-automation-id", "data-e2e", "data-qa-id", "data-test-selector", "aria-label",
    };

    public static Dictionary<string, object?> DescribeElement(IWebDriver driver, IWebElement el)
    {
        var attrs = GetAllAttributes(driver, el);

        string? text = null;
        try { text = el.Text; } catch { text = null; }
        text = text?.Trim();

        var suggestions = SuggestLocators(driver, el);

        var best = suggestions.FirstOrDefault(s => s.Unique) ?? suggestions.FirstOrDefault();

        var info = new Dictionary<string, object?>
        {
            ["tag"] = el.TagName,
            ["text"] = Truncate(text, 200),
            ["attributes"] = attrs,
            ["displayed"] = SafeBool(() => el.Displayed),
            ["enabled"] = SafeBool(() => el.Enabled),
            ["suggestedLocator"] = best?.Expression ?? string.Empty,
            ["suggestedLocators"] = suggestions,
        };

        try { info["generatedCss"] = GetCssPath(driver, el); } catch { info["generatedCss"] = null; }

        try
        {
            var html = ((IJavaScriptExecutor)driver).ExecuteScript("return arguments[0].outerHTML;", el) as string;
            if (html is not null)
                info["outerHtml"] = Truncate(html, 1500);
        }
        catch { info["outerHtml"] = null; }

        return info;
    }

    public static List<LocatorSuggestion> SuggestLocators(IWebDriver driver, IWebElement el)
    {
        var tag = el.TagName;
        var results = new List<(string Strategy, string Expression, Locator Locator)>();

        var id = SafeAttr(el, "id");
        if (!string.IsNullOrWhiteSpace(id))
            results.Add(Build("id", id, null));

        var name = SafeAttr(el, "name");
        if (!string.IsNullOrWhiteSpace(name))
            results.Add(Build("name", name, null));

        foreach (var attr in TestingAttrs)
        {
            var v = SafeAttr(el, attr);
            if (string.IsNullOrWhiteSpace(v)) continue;
            results.Add(Build("attr", v, attr));
        }

        var aria = SafeAttr(el, "aria-label");
        if (!string.IsNullOrWhiteSpace(aria))
            results.Add(Build("attr", aria, "aria-label"));

        string? text = null;
        try { text = el.Text; } catch { text = null; }
        text = text?.Trim();
        bool clickable = tag.Equals("button", StringComparison.OrdinalIgnoreCase)
            || tag.Equals("a", StringComparison.OrdinalIgnoreCase)
            || string.Equals(SafeAttr(el, "role"), "button", StringComparison.OrdinalIgnoreCase)
            || string.Equals(SafeAttr(el, "type"), "submit", StringComparison.OrdinalIgnoreCase)
            || string.Equals(SafeAttr(el, "type"), "button", StringComparison.OrdinalIgnoreCase);
        if (clickable && !string.IsNullOrWhiteSpace(text))
            results.Add(TagText(tag, text!));

        var cls = SafeAttr(el, "class");
        if (!string.IsNullOrWhiteSpace(cls))
        {
            var tokens = cls.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Distinct().ToList();
            if (tokens.Count > 0)
            {
                var classes = string.Join(" ", tokens);
                results.Add(("Class",
                    $"Loc.Tag({LocatorFactory.Literal(tag)}).Class({LocatorFactory.Literal(classes)})",
                    Loc.Tag(tag).Class(classes)));
            }
        }

        if (!clickable && !string.IsNullOrWhiteSpace(text) && text!.Length <= 60)
            results.Add(TagText(tag, text!));

        var seen = new HashSet<string>();
        var suggestions = new List<LocatorSuggestion>();
        foreach (var c in results.Where(c => seen.Add(c.Expression)).Take(6))
        {
            int count = CountMatches(driver, c.Locator);
            suggestions.Add(new LocatorSuggestion(c.Strategy, c.Expression, count, count == 1));
        }

        if (suggestions.Count == 0 || suggestions.All(s => !s.Unique))
        {
            try
            {
                var css = GetCssPath(driver, el);
                if (!string.IsNullOrWhiteSpace(css))
                {
                    int c = CountMatches(driver, Loc.Css(css));
                    if (c >= 1)
                        suggestions.Add(new LocatorSuggestion("CssPath", $"Loc.Css({LocatorFactory.Literal(css)})", c, c == 1));
                }
            }
            catch
            {
                // ignored
            }
        }

        var verified = suggestions.Where(s => s.MatchCount >= 1).ToList();
        if (verified.Count == 0) verified = suggestions; // keep unverified as last resort if nothing matched

        var ordered = verified
            .OrderByDescending(s => s.Unique)
            .ThenBy(s => s.MatchCount < 0 ? int.MaxValue : s.MatchCount)
            .ToList();
        return ordered;
    }

    private static (string Strategy, string Expression, Locator Locator) Build(string strategy, string value, string? attributeName)
    {
        var built = LocatorFactory.Build(strategy, value, attributeName);
        return (strategy, built.Expression, built.Locator);
    }

    private static (string Strategy, string Expression, Locator Locator) TagText(string tag, string text) =>
        ("Text",
            $"Loc.Tag({LocatorFactory.Literal(tag)}).Text({LocatorFactory.Literal(text)})",
            Loc.Tag(tag).Text(text));

    private static int CountMatches(IWebDriver driver, Locator locator)
    {
        try { return driver.FindElements(locator.ToBy()).Count; }
        catch { return -1; }
    }

    private static Dictionary<string, string?> GetAllAttributes(IWebDriver driver, IWebElement el)
    {
        var result = new Dictionary<string, string?>();
        try
        {
            var js = (IJavaScriptExecutor)driver;
            var obj = js.ExecuteScript(
                "var o={}; var a=arguments[0].attributes; for(var i=0;i<a.length;i++) o[a[i].name]=a[i].value; return o;",
                el);
            if (obj is Dictionary<string, object> d)
            {
                foreach (var kv in d)
                    result[kv.Key] = kv.Value?.ToString();
            }
        }
        catch
        {
            // ignored
        }

        if (result.Count == 0)
        {
            foreach (var a in new[] { "id", "name", "class", "type", "value", "placeholder", "href", "data-testid", "data-test-id", "aria-label", "title", "role" })
            {
                try { result[a] = el.GetAttribute(a); } catch { result[a] = null; }
            }
        }
        return result;
    }

    private static string GetCssPath(IWebDriver driver, IWebElement el)
    {
        var js = (IJavaScriptExecutor)driver;
        var r = js.ExecuteScript(@"
            function getCssPath(el){
              if (el.id) return '#' + CSS.escape(el.id);
              const path=[];
              let node=el;
              while (node && node.nodeType===1){
                let sel=node.nodeName.toLowerCase();
                if (node.id){ sel='#'+CSS.escape(node.id); path.unshift(sel); break; }
                let sib=node, nth=1;
                while (sib=sib.previousElementSibling){ if (sib.nodeName.toLowerCase()===sel) nth++; }
                if (nth>1) sel += ':nth-of-type('+nth+')';
                if (node.className && typeof node.className==='string'){
                  const cls=node.className.trim().split(/\s+/).filter(Boolean);
                  if (cls.length) sel += '.' + cls.map(c=>CSS.escape(c)).join('.');
                }
                path.unshift(sel);
                node=node.parentElement;
              }
              return path.join(' > ');
            }
            return getCssPath(arguments[0]);
        ", el);
        return r?.ToString() ?? string.Empty;
    }

    /// <summary>
    /// Searches the light DOM and then recursively through all open Shadow DOM roots
    /// for elements matching <paramref name="by"/>. Returns all matches.
    /// </summary>
    public static List<IWebElement> FindElementsDeep(IWebDriver driver, By by)
    {
        var results = new List<IWebElement>();
        var seen = new HashSet<IWebElement>(new ReferenceComparer());
        try
        {
            foreach (var el in driver.FindElements(by))
            {
                if (seen.Add(el)) results.Add(el);
            }
        }
        catch { /* ignore */ }

        try
        {
            foreach (var el in SearchShadowRootsDeep(driver, by))
            {
                if (seen.Add(el)) results.Add(el);
            }
        }
        catch { /* ignore */ }

        return results;
    }

    private static List<IWebElement> SearchShadowRootsDeep(ISearchContext context, By by)
    {
        var found = new List<IWebElement>();
        var seen = new HashSet<IWebElement>(new ReferenceComparer());

        // Try direct match in this context first (already done by caller for root; here for shadow roots)
        try
        {
            foreach (var el in context.FindElements(by))
            {
                if (seen.Add(el)) found.Add(el);
            }
        }
        catch { /* ignore */ }

        // Descend into shadow roots
        IEnumerable<IWebElement> children;
        try { children = context.FindElements(By.CssSelector("*")); }
        catch { children = Array.Empty<IWebElement>(); }

        foreach (var child in children)
        {
            ISearchContext? shadowRoot = null;
            try { shadowRoot = child.GetShadowRoot(); }
            catch (NoSuchShadowRootException) { }
            catch (StaleElementReferenceException) { }
            catch (WebDriverException) { }

            if (shadowRoot == null) continue;

            foreach (var el in SearchShadowRootsDeep(shadowRoot, by))
            {
                if (seen.Add(el)) found.Add(el);
            }
        }

        return found;
    }

    private sealed class ReferenceComparer : IEqualityComparer<IWebElement>
    {
        public bool Equals(IWebElement? x, IWebElement? y) => ReferenceEquals(x, y);
        public int GetHashCode(IWebElement obj) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj);
    }

    public static string SafeAttr(IWebElement el, string name)
    {
        try { return el.GetAttribute(name) ?? string.Empty; } catch { return string.Empty; }
    }

    private static bool SafeBool(Func<bool> f)
    {
        try { return f(); } catch { return false; }
    }

    public static string Truncate(string? s, int max)
    {
        if (string.IsNullOrEmpty(s)) return string.Empty;
        return s.Length <= max ? s : s.Substring(0, max) + "...";
    }
}

public record LocatorSuggestion(string Strategy, string Expression, int MatchCount, bool Unique);
public record ElementHandle(string Strategy, string Value);

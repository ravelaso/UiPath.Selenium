using System.ComponentModel;
using OpenQA.Selenium;
using ModelContextProtocol.Server;
using Ravelaso.UiPath.Selenium.Core;

namespace Ravelaso.UiPath.Selenium.Mcp.Tools;

[McpServerToolType]
public static class DiscoveryTools
{
    [McpServerTool(ReadOnly = true), Description("Find elements on the current page. strategy: id|name|css|xpath|tag|text|class|attr. For 'attr', pass attributeName too. Returns tag, text, attributes, and a suggested Loc.* expression per element. Read the 'readme' or 'quickstart' resource for the RavelasoWebClient API.")]
    public static string BrowserFindElements(
        BrowserSession session,
        [Description("Strategy: id, name, css, xpath, tag, text, class, attr.")] string strategy,
        [Description("Value to match (id value, css selector, xpath, tag name, text substring, class name, or attr value).")] string value,
        [Description("Max number of elements to return.")] int limit = 25,
        [Description("Attribute name when strategy=attr.")] string? attributeName = null)
    {
        var driver = session.Client.Driver;
        (Locator Locator, string Expression) built;
        try { built = LocatorFactory.Build(strategy, value, attributeName); }
        catch (Exception ex) { return $"Error building locator: {ex.Message}"; }

        List<IWebElement> elements;
        try { elements = McpHelpers.FindElementsDeep(driver, built.Locator.ToBy()); }
        catch (Exception ex) { return $"Find failed: {ex.Message}"; }

        var list = new List<Dictionary<string, object?>>();
        foreach (var el in elements.Take(Math.Max(1, limit)))
        {
            try { list.Add(McpHelpers.DescribeElement(driver, el)); } catch { /* skip stale */ }
        }

        return McpHelpers.ToJson(new { strategy, value, locator = built.Expression, count = elements.Count, returned = list.Count, elements = list });
    }

    [McpServerTool(ReadOnly = true), Description("Get detailed info for a single element located by strategy+value (first match).")]
    public static string BrowserGetElement(
        BrowserSession session,
        [Description("Strategy: id, name, css, xpath, tag, text, class, attr.")] string strategy,
        [Description("Value to match.")] string value,
        [Description("Attribute name when strategy=attr.")] string? attributeName = null)
    {
        var driver = session.Client.Driver;
        (Locator Locator, string Expression) built;
        try { built = LocatorFactory.Build(strategy, value, attributeName); }
        catch (Exception ex) { return $"Error building locator: {ex.Message}"; }

        try
        {
            var els = McpHelpers.FindElementsDeep(driver, built.Locator.ToBy());
            if (els.Count == 0) throw new NoSuchElementException();
            var el = els[0];
            var info = McpHelpers.DescribeElement(driver, el);
            info["locator"] = built.Expression;
            return McpHelpers.ToJson(info);
        }
        catch (NoSuchElementException)
        {
            return McpHelpers.ToJson(new { found = false, strategy, value, locator = built.Expression });
        }
        catch (Exception ex)
        {
            return $"Error: {ex.Message}";
        }
    }

    [McpServerTool(ReadOnly = true), Description("List all input/textarea/select elements on the page (useful for finding login fields).")]
    public static string BrowserListInputs(BrowserSession session)
    {
        var driver = session.Client.Driver;
        var els = McpHelpers.FindElementsDeep(driver, By.CssSelector("input, textarea, select"));
        var list = els.Select(el => McpHelpers.DescribeElement(driver, el)).ToList();
        return McpHelpers.ToJson(new { count = els.Count, elements = list });
    }

    [McpServerTool(ReadOnly = true), Description("List all button and submit input elements on the page.")]
    public static string BrowserListButtons(BrowserSession session)
    {
        var driver = session.Client.Driver;
        var els = McpHelpers.FindElementsDeep(driver, By.CssSelector("button, input[type='submit'], input[type='button'], a[role='button']"));
        var list = els.Select(el => McpHelpers.DescribeElement(driver, el)).ToList();
        return McpHelpers.ToJson(new { count = els.Count, elements = list });
    }

    [McpServerTool(ReadOnly = true), Description("List all interactive/clickable elements (links, buttons, menuitems, and elements with data-t-id, ng-click, ui-sref, role, tabindex). Use this to discover navigation menus and clickable UI in SPAs where plain link/button lists are empty.")]
    public static string BrowserListInteractive(BrowserSession session,
        [Description("Max number of elements to return.")] int limit = 60)
    {
        var driver = session.Client.Driver;
        try
        {
            var els = McpHelpers.FindElementsDeep(driver, By.CssSelector(
                "a, button, [role], [data-t-id], [data-tid], [ng-click], [ui-sref], [tabindex]"));
            var list = new List<Dictionary<string, object?>>();
            foreach (var el in els)
            {
                try
                {
                    if (list.Count >= limit) break;
                    list.Add(McpHelpers.DescribeElement(driver, el));
                }
                catch { /* skip stale */ }
            }
            return McpHelpers.ToJson(new { count = els.Count, returned = list.Count, elements = list });
        }
        catch (Exception ex)
        {
            return $"Error: {ex.Message}";
        }
    }

    [McpServerTool(ReadOnly = true), Description("Wait until visible text appears on the page (useful for SPA render timing). Returns true if found within timeout.")]
    public static string BrowserWaitForText(BrowserSession session,
        [Description("Text to wait for (substring).")] string text,
        [Description("Timeout in seconds.")] int timeoutSeconds = 10)
    {
        var built = LocatorFactory.Build("text", text, null);
        var found = session.Client.WaitFor(built.Locator, null, TimeSpan.FromSeconds(timeoutSeconds));
        return McpHelpers.ToJson(new { found, locator = built.Expression });
    }

    [McpServerTool(ReadOnly = true), Description("Check whether an element exists. strategy+value locate it; returns true/false (no throw).")]
    public static string BrowserExists(
        BrowserSession session,
        [Description("Strategy: id, name, css, xpath, tag, text, class, attr.")] string strategy,
        [Description("Value to match.")] string value,
        [Description("Attribute name when strategy=attr.")] string? attributeName = null)
    {
        (Locator Locator, string Expression) built;
        try { built = LocatorFactory.Build(strategy, value, attributeName); }
        catch (Exception ex) { return $"Error: {ex.Message}"; }

        var exists = session.Client.Exists(built.Locator);
        return McpHelpers.ToJson(new { exists, locator = built.Expression });
    }
}

using System.Collections.ObjectModel;
using System.Text;
using System.Text.RegularExpressions;
using OpenQA.Selenium;
// ReSharper disable CheckNamespace

namespace Ravelaso.UiPath.Selenium.Core;

/// <summary>
/// Fluent, immutable builder for constructing Selenium element selectors.
/// Each chaining method returns a new instance, allowing prefix reuse.
/// Supports implicit conversion to <see cref="By"/> and automatic CSS/XPath rendering.
/// </summary>
public sealed class Locator
{
    internal enum PartKind { Tag, Id, Class, Name, Attribute, Text, Css, XPath, LinkText, PartialLinkText }

    private sealed record Part(PartKind Kind, string Value, string? AttributeName = null, Regex? Regex = null);

    private readonly PartKind? _kind;
    private readonly string? _value;
    private readonly string? _attributeName;
    private readonly Locator? _parent;
    private readonly Regex? _regex;

    /// <summary>
    /// Marker property for explicit chaining reads: <c>Loc.Id("x").And.Class("y")</c>.
    /// Equivalent to omitting it: <c>Loc.Id("x").Class("y")</c>.
    /// </summary>
    public Locator And => this;

    internal Locator(PartKind kind, string value, string? attributeName = null, Locator? parent = null, Regex? regex = null)
    {
        _kind = kind;
        _value = value;
        _attributeName = attributeName;
        _parent = parent;
        _regex = regex;
    }

    #region Chaining methods

    /// <summary>Add an HTML tag condition.</summary>
    public Locator Tag(string tagName) => new(PartKind.Tag, tagName, null, this);

    /// <summary>Add an HTML tag condition (regex on tag name).</summary>
    public Locator Tag(Regex regex) => new(PartKind.Tag, regex.ToString(), null, this, regex);

    /// <summary>Add an id attribute condition.</summary>
    public Locator Id(string id) => new(PartKind.Id, id, null, this);

    /// <summary>Add an id attribute condition (regex on id value).</summary>
    public Locator Id(Regex regex) => new(PartKind.Id, regex.ToString(), null, this, regex);

    /// <summary>
    /// Add one or more CSS class conditions (exact token matches).
    /// Whitespace-separated class names are split into individual conditions,
    /// so <c>Loc.Tag("button").Class("a b")</c> requires both classes.
    /// </summary>
    public Locator Class(string className)
    {
        if (string.IsNullOrWhiteSpace(className))
            throw new ArgumentException("Class name cannot be empty.", nameof(className));

        var result = this;
        foreach (var token in className.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            result = new(PartKind.Class, token, null, result);

        return result;
    }

    /// <summary>Add a CSS class condition (regex on the full class attribute).</summary>
    public Locator Class(Regex regex) => new(PartKind.Class, regex.ToString(), null, this, regex);

    /// <summary>Add a name attribute condition.</summary>
    public Locator Name(string name) => new(PartKind.Name, name, null, this);

    /// <summary>Add a name attribute condition (regex on name value).</summary>
    public Locator Name(Regex regex) => new(PartKind.Name, regex.ToString(), null, this, regex);

    /// <summary>Add a custom attribute condition.</summary>
    public Locator Attr(string attributeName, string value) => new(PartKind.Attribute, value, attributeName, this);

    /// <summary>Add a custom attribute condition (regex on the attribute value).</summary>
    public Locator Attr(string attributeName, Regex valueRegex) => new(PartKind.Attribute, valueRegex.ToString(), attributeName, this, valueRegex);

    /// <summary>Add a text condition (forces XPath mode).</summary>
    public Locator Text(string text) => new(PartKind.Text, text, null, this);

    /// <summary>Add a text condition (regex; forces XPath mode).</summary>
    public Locator Text(Regex regex) => new(PartKind.Text, regex.ToString(), null, this, regex);

    /// <summary>Add a CSS selector fragment (must be a compound selector without combinators).</summary>
    public Locator Css(string css) => new(PartKind.Css, css, null, this);

    /// <summary>Add an XPath root (forces XPath mode).</summary>
    public Locator XPath(string xpath) => new(PartKind.XPath, xpath, null, this);

    /// <summary>Add an exact link text condition (for &lt;a&gt; tags only; forces XPath mode).</summary>
    public Locator LinkText(string text) => new(PartKind.LinkText, text, null, this);

    /// <summary>Add an exact link text condition (regex; for &lt;a&gt; tags only; forces XPath mode).</summary>
    public Locator LinkText(Regex regex) => new(PartKind.LinkText, regex.ToString(), null, this, regex);

    /// <summary>Add a partial link text condition (for &lt;a&gt; tags only; forces XPath mode).</summary>
    public Locator PartialLinkText(string text) => new(PartKind.PartialLinkText, text, null, this);

    /// <summary>Add a partial link text condition (regex; for &lt;a&gt; tags only; forces XPath mode).</summary>
    public Locator PartialLinkText(Regex regex) => new(PartKind.PartialLinkText, regex.ToString(), null, this, regex);

    #endregion

    #region Conversion to By

    /// <summary>
    /// Converts the locator to a Selenium <see cref="By"/>.
    /// Automatically selects between native By (single condition) and composite selectors (CSS/XPath).
    /// </summary>
    public By ToBy()
    {
        var parts = Flatten();
        var regexParts = parts.Where(p => p.Regex != null).ToList();

        // No regex: existing behavior
        if (regexParts.Count == 0)
            return BuildBy(parts);

        // Regex present: coarse base selector + client-side filter
        var baseParts = parts.Where(p => p.Regex == null).ToList();
        var baseBy = baseParts.Count == 0 ? By.XPath("//*") : BuildBy(baseParts);
        return new RegexFilterBy(baseBy, regexParts);
    }

    private static By BuildBy(List<Part> parts)
    {
        if (parts.Count == 0)
            return By.XPath("//*");

        // Detect mode
        var hasXPath = parts.Any(p => p.Kind == PartKind.XPath);
        var hasText = parts.Any(p => p.Kind == PartKind.Text);
        var hasLinkText = parts.Any(p => p.Kind == PartKind.LinkText || p.Kind == PartKind.PartialLinkText);

        // Single condition: return native By
        if (parts.Count == 1)
            return PartToNativeBy(parts[0]);

        // Multiple conditions: select mode
        if (hasXPath || hasText || hasLinkText)
            return BuildXPath(parts);

        return BuildCss(parts);
    }

    private static By PartToNativeBy(Part p) => p.Kind switch
    {
        PartKind.Id => By.Id(p.Value),
        PartKind.Name => By.Name(p.Value),
        PartKind.Class => By.ClassName(p.Value),
        PartKind.Tag => By.TagName(p.Value),
        PartKind.Css => By.CssSelector(p.Value),
        PartKind.XPath => By.XPath(p.Value),
        PartKind.LinkText => By.LinkText(p.Value),
        PartKind.PartialLinkText => By.PartialLinkText(p.Value),
        PartKind.Attribute => By.CssSelector($"[{p.AttributeName}=\"{EscapeCssString(p.Value)}\"]"),
        PartKind.Text => By.XPath($"//*[contains(normalize-space(text()), {QuoteXPath(p.Value)})]"),
        _ => throw new InvalidOperationException($"Unknown PartKind: {p.Kind}")
    };

    private static By BuildCss(List<Part> parts)
    {
        var cssParts = parts.Where(p => p.Kind == PartKind.Css).ToList();

        // Validate CSS fragments without combinators
        foreach (var css in cssParts)
        {
            if (HasCombinators(css.Value))
                throw new InvalidOperationException(
                    $"CSS selector '{css.Value}' contains combinators and cannot be combined with other conditions. " +
                    "Use Loc.XPath(...) for this case.");
        }

        var sb = new StringBuilder();

        // Tag
        var tag = parts.FirstOrDefault(p => p.Kind == PartKind.Tag);
        if (tag != null) sb.Append(tag.Value);

        // Raw CSS fragments
        foreach (var css in cssParts) sb.Append(css.Value);

        // ID
        var id = parts.FirstOrDefault(p => p.Kind == PartKind.Id);
        if (id != null)
            sb.Append(IsSafeCssIdentifier(id.Value) ? "#" + id.Value : $"[id=\"{EscapeCssString(id.Value)}\"]");

        // Classes
        foreach (var cls in parts.Where(p => p.Kind == PartKind.Class))
            sb.Append(IsSafeCssIdentifier(cls.Value) ? "." + cls.Value : $"[class~=\"{EscapeCssString(cls.Value)}\"]");

        // Name
        var name = parts.FirstOrDefault(p => p.Kind == PartKind.Name);
        if (name != null) sb.Append($"[name=\"{EscapeCssString(name.Value)}\"]");

        // Custom attributes
        foreach (var attr in parts.Where(p => p.Kind == PartKind.Attribute))
            sb.Append($"[{attr.AttributeName}=\"{EscapeCssString(attr.Value)}\"]");

        return By.CssSelector(sb.ToString());
    }

    private static By BuildXPath(List<Part> parts)
    {
        var root = parts.FirstOrDefault(p => p.Kind == PartKind.XPath);
        var sb = new StringBuilder(root?.Value ?? "//*");

        foreach (var p in parts)
        {
            switch (p.Kind)
            {
                case PartKind.Id:
                    sb.Append($"[@id={QuoteXPath(p.Value)}]");
                    break;
                case PartKind.Name:
                    sb.Append($"[@name={QuoteXPath(p.Value)}]");
                    break;
                case PartKind.Class:
                    sb.Append($"[contains(concat(' ', normalize-space(@class), ' '), {QuoteXPath(" " + p.Value + " ")})]");
                    break;
                case PartKind.Attribute:
                    sb.Append($"[@{p.AttributeName}={QuoteXPath(p.Value)}]");
                    break;
                case PartKind.Tag:
                    sb.Append($"[local-name()={QuoteXPath(p.Value)}]");
                    break;
                case PartKind.Text:
                    sb.Append($"[contains(normalize-space(text()), {QuoteXPath(p.Value)})]");
                    break;
                case PartKind.LinkText:
                    sb.Append($"[normalize-space(text())={QuoteXPath(p.Value)}]");
                    break;
                case PartKind.PartialLinkText:
                    sb.Append($"[contains(normalize-space(text()), {QuoteXPath(p.Value)})]");
                    break;
            }
        }

        return By.XPath(sb.ToString());
    }

    #endregion

    #region Regex filtering By subclass

    private sealed class RegexFilterBy : By
    {
        private readonly By _base;
        private readonly IReadOnlyList<Part> _regexParts;

        public RegexFilterBy(By baseBy, IReadOnlyList<Part> regexParts)
            : base(baseBy.Mechanism, baseBy.Criteria)
        {
            _base = baseBy;
            _regexParts = regexParts;
        }

        public override ReadOnlyCollection<IWebElement> FindElements(ISearchContext context)
        {
            var candidates = _base.FindElements(context);
            return candidates.Where(e =>
            {
                try
                {
                    return _regexParts.All(p =>
                    {
                        string? actual = p.Kind switch
                        {
                            PartKind.Text or PartKind.LinkText or PartKind.PartialLinkText => SafeText(e),
                            PartKind.Attribute => e.GetAttribute(p.AttributeName ?? string.Empty),
                            PartKind.Tag => e.TagName,
                            PartKind.Id => e.GetAttribute("id"),
                            PartKind.Name => e.GetAttribute("name"),
                            PartKind.Class => e.GetAttribute("class"),
                            _ => null
                        };
                        return p.Regex!.IsMatch(actual ?? string.Empty);
                    });
                }
                catch
                {
                    return false;
                }
            }).ToList().AsReadOnly();
        }

        public override IWebElement FindElement(ISearchContext context)
        {
            var first = FindElements(context).FirstOrDefault();
            if (first == null)
                throw new NoSuchElementException($"No element matched regex filter. Base: {_base}");
            return first;
        }

        private static string? SafeText(IWebElement e)
        {
            try { return e.Text; }
            catch { return null; }
        }
    }

    #endregion

    #region Implicit conversion to By

    /// <summary>Implicit conversion to <see cref="By"/> for direct use in Selenium methods.</summary>
    public static implicit operator By(Locator locator) => locator.ToBy();

    #endregion

    #region ToString

    /// <summary>Returns a string representation of the generated selector.</summary>
    public override string ToString() => ToBy().ToString();

    #endregion

    #region Private helpers

    private List<Part> Flatten()
    {
        var stack = new Stack<Part>();
        var current = this;

        while (current != null)
        {
            if (current._kind.HasValue)
                stack.Push(new Part(current._kind.Value, current._value!, current._attributeName, current._regex));
            current = current._parent;
        }

        return stack.ToList(); // LIFO → root first
    }

    private static string QuoteXPath(string value)
    {
        if (!value.Contains('\''))
            return $"'{value}'";
        if (!value.Contains('"'))
            return $"\"{value}\"";

        // Both characters present: use concat
        var segments = value.Split('\'');
        var sb = new StringBuilder("concat(");
        for (var i = 0; i < segments.Length; i++)
        {
            if (i > 0) sb.Append(", \"'\", ");
            sb.Append('\'').Append(segments[i]).Append('\'');
        }
        sb.Append(')');
        return sb.ToString();
    }

    /// <summary>
    /// Escapes a value for use inside a CSS attribute string.
    /// Returns the escaped content WITHOUT surrounding quotes; callers add the quotes.
    /// </summary>
    private static string EscapeCssString(string value)
        => value.Replace("\\", "\\\\").Replace("\"", "\\\"");

    private static bool IsSafeCssIdentifier(string value)
    {
        if (string.IsNullOrEmpty(value)) return false;
        if (!char.IsLetter(value[0]) && value[0] != '_' && value[0] != '-') return false;
        return value.All(c => char.IsLetterOrDigit(c) || c == '_' || c == '-');
    }

    private static bool HasCombinators(string css)
    {
        char quote = '\0';
        for (int i = 0; i < css.Length; i++)
        {
            var c = css[i];
            if (quote != '\0')
            {
                if (c == quote) quote = '\0';
                continue;
            }
            if (c == '"' || c == '\'') { quote = c; continue; }
            if (c == '>' || c == '+' || c == '~' || c == ',') return true;
            if (char.IsWhiteSpace(c)) return true;
        }
        return false;
    }

    #endregion

    #region Anchor System

    /// <summary>
    /// Creates an anchor point for relative element searching.
    /// The anchor system finds target elements relative to a reference (anchor) element,
    /// useful for dynamic tables, forms, and lists where positions change.
    ///
    /// Example:
    /// <code>
    /// var downloadBtn = Loc.Anchor(Loc.Text("2026-10-22"))
    ///     .Find(Loc.Css("button.download"))
    ///     .Resolve();
    ///
    /// client.Click(downloadBtn);
    /// </code>
    /// </summary>
    /// <param name="driver">The WebDriver instance to use for element searches.</param>
    /// <returns>A new AnchorLocator configured with this locator as the anchor point.</returns>
    public AnchorLocator Anchor(IWebDriver driver)
    {
        return new AnchorLocator(driver, this);
    }

    #endregion
}

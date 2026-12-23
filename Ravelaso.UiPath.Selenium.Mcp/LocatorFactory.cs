using Ravelaso.UiPath.Selenium.Core;

namespace Ravelaso.UiPath.Selenium.Mcp;

/// <summary>
/// Maps the strategy/value pairs used by MCP tools to library <see cref="Locator"/> objects,
/// and renders the equivalent <c>Loc.*</c> C# expression so the agent can reuse it in code.
/// </summary>
internal static class LocatorFactory
{
    public static (Locator Locator, string Expression) Build(string strategy, string value, string? attributeName)
    {
        switch (strategy.ToLowerInvariant())
        {
            case "id":
                return (Loc.Id(value), $"Loc.Id({Literal(value)})");
            case "name":
                return (Loc.Name(value), $"Loc.Name({Literal(value)})");
            case "css":
                return (Loc.Css(value), $"Loc.Css({Literal(value)})");
            case "xpath":
                return (Loc.XPath(value), $"Loc.XPath({Literal(value)})");
            case "tag":
                return (Loc.Tag(value), $"Loc.Tag({Literal(value)})");
            case "text":
                return (Loc.Text(value), $"Loc.Text({Literal(value)})");
            case "class":
                return (Loc.Class(value), $"Loc.Class({Literal(value)})");
            case "attr":
                if (string.IsNullOrWhiteSpace(attributeName))
                    throw new ArgumentException("attributeName required for attr strategy");
                return (Loc.Attr(attributeName, value), $"Loc.Attr({Literal(attributeName)}, {Literal(value)})");
            default:
                throw new ArgumentException($"Unknown strategy '{strategy}'");
        }
    }

    public static string Literal(string value) =>
        "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
}

using System.Reflection;
using System.ComponentModel;
using ModelContextProtocol.Server;

namespace Ravelaso.UiPath.Selenium.Mcp;

/// <summary>
/// Exposes the library README, QuickStart, agent workflow guide, and a condensed
/// API reference as MCP resources so the agent has the full API reference in context.
/// Docs are embedded in the exe, so they ship with the published binary.
/// </summary>
[McpServerResourceType]
public static class LibraryResources
{
    private static string ReadEmbedded(string suffix)
    {
        var asm = Assembly.GetExecutingAssembly();
        var fullName = asm.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
        if (fullName is null)
            return $"Resource '{suffix}' not found. Embedded resources: {string.Join(", ", asm.GetManifestResourceNames())}";
        using var stream = asm.GetManifestResourceStream(fullName)!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    [McpServerResource(UriTemplate = "resource://mcp/readme", Name = "readme", Title = "Library README", MimeType = "text/markdown"), Description("Ravelaso.UiPath.Selenium library README — full API reference (navigation, interaction, locators, anchors, downloads, tables, etc.).")]
    public static string Readme() => ReadEmbedded("README.md");

    [McpServerResource(UriTemplate = "resource://mcp/quickstart", Name = "quickstart", Title = "QuickStart", MimeType = "text/markdown"), Description("Quick-start code examples for Ravelaso.UiPath.Selenium — login flow, anchors, downloads, tables, scrolling.")]
    public static string Quickstart() => ReadEmbedded("QUICKSTART.md");

    [McpServerResource(UriTemplate = "resource://mcp/agent-guide", Name = "agent-guide", Title = "Agent Workflow Guide", MimeType = "text/plain"), Description("Agent workflow guide for Ravelaso.UiPath.Selenium MCP — how to start, navigate, discover, interact, and clean up browser automation.")]
    public static string AgentGuide() => @"Ravelaso.UiPath.Selenium MCP - Agent Workflow Guide

1. Read the readme, quickstart, api-reference, and agent-guide resources.
2. Start a browser:
   - browser_start(browser=Edge|Chrome|Firefox, headless=false)
3. Navigate:
   - browser_navigate(url)
4. Discover elements:
   - browser_find_elements / browser_list_inputs / browser_list_buttons / browser_list_interactive
   - Use returned suggested Loc.* expressions when writing automation code.
5. Interact:
   - browser_click, browser_type, browser_wait_for, browser_get_text, browser_get_attribute
6. Downloads/uploads:
   - Use browser_download/browser_upload tools when available; otherwise use the library API from readme/quickstart.
7. Finish:
   - browser_stop

Rules:
- Do not write raw Selenium code; use the RavelasoWebClient API and MCP tools.
- Prefer stable locators: id, name, data-t-id, css, text.
- Use browser_wait_for_text for SPA render timing.
- Use browser_get_page_source with offset for large pages.
";

    [McpServerResource(UriTemplate = "resource://mcp/api-reference", Name = "api-reference", Title = "Condensed API Reference", MimeType = "text/plain"), Description("Condensed API reference for Ravelaso.UiPath.Selenium. Use this to write automation code without reading the full resources. Covers client creation, navigation, interaction, locators, waits, and anchors.")]
    public static string ApiReference() => @"Ravelaso.UiPath.Selenium — Condensed API Reference

== CLIENT CREATION ==
using Ravelaso.UiPath.Selenium.Core;
var options = new BrowserOptions { Maximize = true, GlobalDelay = TimeSpan.FromSeconds(1), ElementWaitTimeout = TimeSpan.FromSeconds(10) };
using var client = new RavelasoWebClient(WebBrowser.Edge, options);
// Attach to existing: new BrowserOptions { DebuggerAddress = ""localhost:9222"" }

== NAVIGATION ==
client.Navigate(url);  client.GetUrl();  client.GetTitle();  client.GetPageSource();  client.Screenshot(path);

== INTERACTION ==
Signature order for all methods: (target, beforeStepDelay?, timeout?). Pass timeout by name: timeout: TimeSpan.FromSeconds(n)
client.Click(locator);  client.Click(locator, timeout: t);
client.DoubleClick(locator);  client.Hover(locator);  client.HoverAndClick(button, hoverTarget);
client.ClickJs(locator);  client.ClickHidden(locator, hoverTarget);
client.Type(locator, text);  client.Type(locator, text, clear: false);
client.Select(locator, value);  client.SelectByIndex(locator, index);

== READING ==
client.GetText(locator);  client.GetAttribute(locator, attr);

== WAITS & CHECKS ==
client.WaitFor(locator, timeout: t);  client.WaitFor(anchor, timeout: t);
client.Exists(locator);  client.Exists(locator, timeout: t);  client.Exists(anchor, timeout: t);
client.IsDisplayed(locator, timeout: t);

== LOCATORS (Loc.*) ==
Loc.Id(""x"")  Loc.Name(""x"")  Loc.Class(""cls"")  Loc.Tag(""button"")
Loc.Css("".btn"")  Loc.Attr(""data-t-id"", ""value"")  Loc.Text(""Save"")
Loc.Tag(""button"").And.Class(""primary"").And.Attr(""type"", ""submit"")
Loc.Anchor(anchor).Find(target)  Loc.Anchor(a).Anchor(b).Find(target)

== ANCHORS ==
var el = Loc.Anchor(Loc.Text(""ref"")).Find(Loc.Tag(""button"").Class(""action""));
client.Click(el);  client.WaitFor(el, timeout: t);  client.Exists(el, timeout: t);
client.ResolveAnchor(anchor);  // returns a Locator for the matched element

== DOWNLOADS ==
client.DownloadFile(button, path, overwrite: true);
await client.DownloadFileAsync(button, path, cancellationToken: ct);

== UPLOADS ==
client.UploadFile(Loc.Css(""input[type='file']""), path);
await client.UploadFileAsync(locator, path, cancellationToken: ct);

== SHADOW DOM ==
client.FindInShadowRoot(hostLocator, targetLocator);  client.ExistsInShadowRoot(host, target);
client.ClickShadow(hostLocator, targetLocator);
Note: the client also searches open shadow roots automatically for every method above.

== SCROLLING ==
client.Scroll(dir, amount);  client.Scroll(dir, amount, container);
client.ScrollTo(dir, target);  client.ScrollTo(dir, target, container);
client.GetScrollables();

== TABLES ==
client.ExtractTable(locator, options);  client.ExtractTable(locator, dataTable, options);

== ZOOM ==
client.SetZoom(0.8);  client.ResetZoom();

== NOTES ==
- Public methods accept Locator (Loc.*) or AnchorLocator only. Selenium By is internal to the library.
- Use Loc.Id/Name/Attr for stable selectors; avoid fragile XPath.
- WaitFor/Exists/IsDisplayed accept both Locator and AnchorLocator where listed above.
- GlobalDelay applies before each operation (configurable).";
}
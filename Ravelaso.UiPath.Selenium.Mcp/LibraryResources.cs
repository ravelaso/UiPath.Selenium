using System.Reflection;
using System.IO;
using System.ComponentModel;
using ModelContextProtocol.Server;

namespace Ravelaso.UiPath.Selenium.Mcp;

/// <summary>
/// Exposes the library README and QuickStart as MCP resources so the agent
/// has the full API reference in context. Docs are embedded in the exe,
/// so they ship with the published binary — no external files needed.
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

    [McpServerResource, Description("Ravelaso.UiPath.Selenium library README — full API reference (navigation, interaction, locators, anchors, downloads, tables, etc.).")]
    public static string Readme() => ReadEmbedded("README.md");

    [McpServerResource, Description("Quick-start code examples for Ravelaso.UiPath.Selenium — login flow, anchors, downloads, tables, scrolling.")]
    public static string Quickstart() => ReadEmbedded("QUICKSTART.md");

    [McpServerResource(UriTemplate = "resource://mcp/agent-guide", Name = "agent-guide"), Description("Agent workflow guide for Ravelaso.UiPath.Selenium MCP — how to start, navigate, discover, interact, and clean up browser automation.")]
    public static string AgentGuide() => @"Ravelaso.UiPath.Selenium MCP - Agent Workflow Guide

1. Call server_info first.
2. Read resources: readme, quickstart, agent-guide.
3. Start a browser:
   - browser_start(browser=Edge|Chrome|Firefox, headless=false)
4. Navigate:
   - browser_navigate(url)
5. Discover elements:
   - browser_find_elements / browser_list_inputs / browser_list_buttons / browser_list_interactive
   - Use returned suggested Loc.* expressions when writing automation code.
6. Interact:
   - browser_click, browser_type, browser_wait_for, browser_get_text, browser_get_attribute
7. Downloads/uploads:
   - Use browser_download/browser_upload tools when available; otherwise use the library API from readme/quickstart.
8. Finish:
   - browser_stop

Rules:
- Do not write raw Selenium code; use the RavelasoWebClient API and MCP tools.
- Prefer stable locators: id, name, data-t-id, css, text.
- Use browser_wait_for_text for SPA render timing.
- Use browser_get_page_source with offset for large pages.
";
}
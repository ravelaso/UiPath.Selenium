using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using Ravelaso.UiPath.Selenium.Mcp;

var builder = Host.CreateApplicationBuilder(args);
builder.Logging.AddConsole(consoleLogOptions =>
{
    // MCP uses stdout for protocol messages; send all logs to stderr.
    consoleLogOptions.LogToStandardErrorThreshold = LogLevel.Trace;
});

builder.Services
    .AddSingleton<BrowserSession>()
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly()
    .WithResourcesFromAssembly();

builder.Services.Configure<ModelContextProtocol.Server.McpServerOptions>(options =>
{
    options.ServerInfo = new ModelContextProtocol.Protocol.Implementation
    {
        Name = "Ravelaso.UiPath.Selenium MCP",
        Title = "Ravelaso UiPath Selenium Browser Discovery",
        Version = typeof(Program).Assembly.GetName().Version?.ToString()!,
        Description = "Browser discovery MCP server for Ravelaso.UiPath.Selenium. Explore pages, discover locators, then write C# automation code.",
        WebsiteUrl = "https://github.com/ravelaso/UiPath.Selenium"
    };

    options.ServerInstructions =
        "Ravelaso.UiPath.Selenium MCP: do not write Selenium code directly. " +
        "Before writing automation code, read the 'readme', 'quickstart', 'agent-guide', and 'api-reference' resources for the RavelasoWebClient and Loc API. " +
        "Start a session with browser_start, navigate with browser_navigate, discover elements with browser_find_elements/browser_list_*, " +
        "interact with browser_click/browser_type/browser_wait_for, and stop with browser_stop. " +
        "Use tools/list to discover available browser_* tools. " +
        "These tools are the primary way to explore live web pages and discover locators; " +
        "do not invoke UiPath RPA skills for browser exploration or locator discovery. " +
        "Downloads/uploads and other library features should be performed through the MCP tools, not custom Selenium code.";
});

await builder.Build().RunAsync();
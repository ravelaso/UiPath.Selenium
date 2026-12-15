using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Ravelaso.UiPath.Selenium.Core;


namespace Ravelaso.UiPath.Selenium.Tests;

internal class Program
{

    // public static void Main()
    // {
        // var options = new BrowserOptions
        // {
        //     WebBrowser = WebBrowser.Edge,
        //     Maximize = true,
        //     Headless = false,
        //     // DebuggerAddress = "localhost:4321"
        //     // CopyExtensions = true,
        //     // UserDataDir = @"C:\Temp\EdgeDebug"
        // };
        // BrowserLauncher.Launch(options);
        // var client = new RavelasoWebClient(options);

        // Downloads

        // client.Navigate("https://www.jetbrains.com/rider/download/");
        //
        // client.DownloadFile(
        //     Loc.Attr("href", "/rider/download/download-thanks.html?platform=windows").Tag("a"),
        //     @"C:\Data\Rider.exe");
        //
        // client.Navigate("https://opc.dhlparcel.nl/loadcarrier/party-export");

        // var exportButton = Loc.Tag("button").Attr("data-test", "export-data-btn");
        // client.Click(exportButton);
        // var dlButton = Loc.Tag("li").Attr("data-test", "download-csv");
        //
        // var savedPath = client.DownloadFile(dlButton,
        //     @"C:\Data\download.zip",
        //     TimeSpan.FromSeconds(2));

        // Uploads

        // client.Navigate("https://practice.expandtesting.com/upload");
        //
        // client.UploadFile(Loc.Id("fileInput"), @"C:\Data\hello.txt");
        //
        // client.Click(Loc.Id("fileSubmit"));
        //

    // }
    public static async Task Main()
    {

         var serverPath = Path.Combine(AppContext.BaseDirectory, "Ravelaso.UiPath.Selenium.Mcp.exe");

        var transport = new StdioClientTransport(new StdioClientTransportOptions
        {
            Name = "RavelasoSeleniumMcp",
            Command = serverPath,
            Arguments = Array.Empty<string>()
        });

        await using var client = await McpClient.CreateAsync(transport);

        Console.WriteLine($"Server: {client.ServerInfo!.Name} {client.ServerInfo.Version}");
        Console.WriteLine($"Instructions: {client.ServerInstructions}");

        // Tools
        if (client.ServerCapabilities.Tools is not null)
        {
            var tools = await client.ListToolsAsync();
            Console.WriteLine($"Tools ({tools.Count}):");
            foreach (var t in tools) Console.WriteLine($"  - {t.Name}");
        }

        // Resources (+ optional subscriptions)
        if (client.ServerCapabilities.Resources is { Subscribe: true })
        {
            await client.SubscribeToResourceAsync("resource://mcp/readme");
            Console.WriteLine("Subscribed to readme.");
        }
        else if (client.ServerCapabilities.Resources is not null)
        {
            var resources = await client.ListResourcesAsync();
            Console.WriteLine($"Resources ({resources.Count}):");
            foreach (var r in resources)
                Console.WriteLine($"  - {r.Name} ({r.Uri}) [{r.MimeType}]");

            var readme = await client.ReadResourceAsync("resource://mcp/readme");
            var text = readme.Contents.OfType<TextResourceContents>().FirstOrDefault()?.Text;
            Console.WriteLine($"Readme length: {text?.Length ?? 0}");
        }

        // Prompts
        if (client.ServerCapabilities.Prompts is { ListChanged: true })
        {
            var prompts = await client.ListPromptsAsync();
            Console.WriteLine($"Prompts ({prompts.Count})");
        }

        // Completions
        if (client.ServerCapabilities.Completions is not null)
        {
            var result = await client.CompleteAsync(
                new PromptReference { Name = "my_prompt" },
                argumentName: "language",
                argumentValue: "py");
            Console.WriteLine($"Completions returned: {result.Completion.Values.Count}");
        }

        Console.WriteLine("Done.");
    }
}
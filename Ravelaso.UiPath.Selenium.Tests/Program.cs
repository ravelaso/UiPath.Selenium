using System.Text.RegularExpressions;
using Ravelaso.UiPath.Selenium.Core;


namespace Ravelaso.UiPath.Selenium.Tests;

internal class Program
{
    public static void Main()
    {
        var options = new BrowserOptions
        {
            WebBrowser = WebBrowser.Edge,
            Maximize = true,
            Headless = false,
            // DebuggerAddress = "localhost:4321"
            // CopyExtensions = true,
            // UserDataDir = @"C:\Temp\EdgeDebug"
        };
        // BrowserLauncher.Launch(options);
        var client = new RavelasoWebClient(options);

        // Downloads

        // client.Navigate("https://www.jetbrains.com/rider/download/");
        //
        // client.DownloadFile(
        //     Loc.Attr("href", "/rider/download/download-thanks.html?platform=windows").Tag("a"),
        //     @"C:\Data\Rider.exe");
        //
        client.Navigate("https://opc.dhlparcel.nl/loadcarrier/party-export");


        var exportButton = Loc.Tag("button").Attr("data-test", "export-data-btn");
        client.Click(exportButton);
        var dlButton = Loc.Tag("li").Attr("data-test", "download-csv");

        var savedPath = client.DebugDownload(dlButton,
            @"C:\Data\Export.csv",
            TimeSpan.FromSeconds(2));

        // Uploads

        // client.Navigate("https://practice.expandtesting.com/upload");
        //
        // client.UploadFile(Loc.Id("fileInput"), @"C:\Data\hello.txt");
        //
        // client.Click(Loc.Id("fileSubmit"));
        //
    }
}
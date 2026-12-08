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
            // DebuggerAddress = "localhost:4322",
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
        client.Navigate("https://www.google.com/intl/en_uk/chrome/");
        
        var dBut = Loc.Id("download-simplify");

        var rex = Loc.Tag("p").Class(new Regex(@"simplify-download__sniffer"))
            .Text(new Regex(@"For Windows \d+/\d+ 64-bit"));

        client.Exists(rex);
        client.DownloadFile(dBut, @"C:\Data\ChromeInstall.exe");
        
        
        // Uploads
        
        // client.Navigate("https://practice.expandtesting.com/upload");
        //
        // client.UploadFile(Loc.Id("fileInput"), @"C:\Data\hello.txt");
        //
        // client.Click(Loc.Id("fileSubmit"));
        //

    }
}
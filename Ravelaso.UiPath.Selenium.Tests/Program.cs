using Ravelaso.UiPath.Selenium.Core;


namespace Ravelaso.UiPath.Selenium.Tests;

internal class Program
{
    public static void Main()
    {
        Console.WriteLine("");

        var options = new BrowserOptions
        {
            WebBrowser = WebBrowser.Edge,
            Maximize = true,
            Headless = false,
            // DebuggerAddress = "localhost:4322",
            CopyExtensions = true,
            UserDataDir = @"C:\Temp\EdgeDebug"
        };
        
        var client = new RavelasoWebClient(options);
        client.Navigate("https://www.google.com/intl/en_uk/chrome/");

        var dBut = Loc.Id("download-simplify");
        
        client.DownloadFile(dBut, @"C:\Data\ChromeInstall.exe");
        
    }
}
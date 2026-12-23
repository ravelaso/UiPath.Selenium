# Ravelaso.UiPath.Selenium

![Actions](https://github.com/ravelaso/UiPath.Selenium/actions/workflows/publish-nuget-package.yml/badge.svg)
[![NuGet](https://img.shields.io/nuget/v/Ravelaso.UiPath.Selenium.svg)](https://www.nuget.org/packages/Ravelaso.UiPath.Selenium)


Selenium WebDriver wrapper for .NET that simplifies web automation in UiPath Studio 25.10 and .NET projects.

---

## What is it?

Automate web browser interactions from UiPath or .NET:

- Navigate to URLs
- Click, type, and interact with elements
- Wait for dynamic elements
- Find elements relative to anchors
- Download files (WebDriver BiDi)
- Upload files
- Take screenshots
- Zoom pages for wide tables
- Scroll pages and tables (wheel/CDP)
- Extract HTML tables to DataTable
- Work with Shadow DOM

---

## Documentation

- [Quick Start Examples](docs/QUICKSTART.md) — Code examples

---

## Installation

Install from the nuget.org:

```bash
dotnet add package Ravelaso.UiPath.Selenium
```


Install from a cloned repo:

```bash
dotnet build -c Release
```

Copy the `.nupkg` from the `dist/` folder to your NuGet feed.

---

### Build variants

The Package project supports a `BundleSeleniumRuntime` MSBuild property (default `false`):

- Non-bundled (default): `dotnet build -c Release`
  - Same package id (`Ravelaso.UiPath.Selenium`), but depends on `Selenium.WebDriver`/`Selenium.Support` via NuGet.
  - `SeleniumManagerResolver` locates `selenium-manager` from the restored Selenium package.
- Bundled: `dotnet build -c Release -p:BundleSeleniumRuntime=true`
  - Includes Core + Selenium DLLs + `selenium-manager` runtimes; no external Selenium dependency.

### Version Management

Edit `Version.props` to bump version:

```xml
<VersionMajor>1</VersionMajor>
<VersionMinor>0</VersionMinor>
<VersionPatch>2</VersionPatch>
```

Then rebuild: `dotnet build -c Release`

---

## Usage in UiPath Studio 25.10

In a **.NET Invoke Code** activity:

```csharp
using Ravelaso.UiPath.Selenium.Core;

// Create client
var options = new BrowserOptions
{
    Maximize = true,
    GlobalDelay = TimeSpan.FromSeconds(1),
    ElementWaitTimeout = TimeSpan.FromSeconds(10)
};

using var client = new RavelasoWebClient(WebBrowser.Edge, options);

// Navigate
client.Navigate("https://example.com");

// Interact
client.Type(Loc.Id("search"), "my search");
client.Click(Loc.Css("button.search-btn"));

// Wait and get result
if (client.WaitFor(Loc.Id("results"), null, TimeSpan.FromSeconds(10)))
{
    var result = client.GetText(Loc.Id("results"));
    Console.WriteLine(result);
}

// Cleanup
client.Dispose();
```

Element methods take a `Loc` locator or an anchor (`Loc.Anchor(...)`). Selenium's `By` is internal to the library. Pass `timeout:` by name, because the second positional parameter is `beforeStepDelay`.

### Attach to an already running browser

```csharp
var options = new BrowserOptions
{
    DebuggerAddress = "localhost:9222",
    GlobalDelay = TimeSpan.FromSeconds(1),
    ElementWaitTimeout = TimeSpan.FromSeconds(10)
};

using var client = new RavelasoWebClient(WebBrowser.Edge, options);
```

---

## Launching a browser for UiPath attach

Use `BrowserLauncher` to start a Chromium-based browser with remote debugging enabled. Then create the normal client using the same `DebuggerAddress`.

```csharp
var options = new BrowserOptions
{
    WebBrowser = WebBrowser.Edge,
    DebuggerAddress = "localhost:9222",
    Maximize = true,
    GlobalDelay = TimeSpan.FromSeconds(1),
    ElementWaitTimeout = TimeSpan.FromSeconds(10),
    // Chromium 136+ requires a non-default user data directory for remote debugging.
};

var process = BrowserLauncher.Launch(options);

using var client = new RavelasoWebClient(options);

// UiPath can now attach to the same browser window.
// Use UiPath activities for standard automation.
// Use client for difficult steps such as anchors, downloads, zoom, or JavaScript-heavy interactions.
```

Notes:
- If the debug port is already open, `BrowserLauncher.Launch` returns `null`.
- On Chromium 136+ (Edge/Chrome), `--remote-debugging-port` is ignored for the default user data directory. The launcher always uses a non-default directory (temp, or `UserDataDir` if set).
- In UiPath, use **Use Application/Browser** with **Attach to running application**.
- The library and UiPath share the same browser session.


### Debugging Attach

Chromium 136+ ignores `--remote-debugging-port` for the default user data directory.
Use a dedicated (non-default) directory:

```bash
& "C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe" --remote-debugging-port=9222 --user-data-dir="C:\Temp\EdgeDebug"
```


---

## Main capabilities

Navigation, interaction, waits, anchors, downloads via WebDriver BiDi, uploads, scrolling, tables, zoom, Shadow DOM, and regex locators.

See [Quick Start Examples](docs/QUICKSTART.md) for the full API and code samples.

---

## Configuration

```csharp
var options = new BrowserOptions
{
    Maximize = true,                              // Maximize window on startup
    Headless = false,                             // Run without UI
    GlobalDelay = TimeSpan.FromSeconds(1),        // Delay before each action
    ElementWaitTimeout = TimeSpan.FromSeconds(10), // Default wait timeout
    PageLoadTimeout = TimeSpan.FromSeconds(60),   // Page load timeout
    DebuggerAddress = "localhost:9222",           // Attach to existing browser
    // Launch / profile
    UserDataDir = null,                           // Non-default profile dir (null = temp)
    RemoteDebuggingPort = null,                   // Override debug port (null = from DebuggerAddress)
    LaunchTimeout = TimeSpan.FromSeconds(10),     // Wait for debug port
    WindowPosition = null,                       // "x,y"
    StartMaximized = false,                      // --start-maximized
    Incognito = false,
    // Network / security
    Proxy = null,                                // "http://host:port"
    ProxyBypassList = null,                      // comma-separated bypass
    AcceptInsecureCertificates = false,
    DisableWebSecurity = false,
    IgnoreCertificateErrors = false,
    // Runtime
    DisableGpu = false,
    NoSandbox = false,
    DisableExtensions = false,
    UserAgent = null,
    // Downloads / logging
    DisableDownloadSecurityWarnings = false,      // Experimental: skip SmartScreen/SafeBrowsing prompts
    EnableLog = true,                             // Library logs (console, file, Orchestrator). false turns all of them off
    LogLevel = RavelasoLogLevel.Debug,            // None, Error, Warn, Info, Debug (default), Trace. Applies to every destination
    EnableFileLog = false,                        // Write library logs to a daily file
    LogDirectory = null,                          // null = C:\Temp\Logs (Windows) or <temp>/Logs
    EnableUiPathLog = false,                      // Forward library logs to Orchestrator. Pass Log to the client constructor
    // Selenium-level
    PageLoadStrategy = null,                     // Normal/Eager/None
    UnhandledPromptBehavior = null               // Accept/Dismiss/Ignore
};

var client = new RavelasoWebClient(WebBrowser.Edge, options);
```

Supported browsers: Chrome, Edge, Firefox (Not fully tested)

Download options (`fileWatcherTimeout`, `overwrite`) are in the Downloads section, and logging is in the Logging section of [Quick Start Examples](docs/QUICKSTART.md).

---

## License

MIT

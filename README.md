# Ravelaso.UiPath.Selenium

![Actions](https://github.com/ravelaso/UiPath.Selenium/actions/workflows/publish-nuget-package.yml/badge.svg)
[![NuGet](https://img.shields.io/nuget/v/Ravelaso.UiPath.Selenium.svg)](https://www.nuget.org/packages/Ravelaso.UiPath.Selenium)

A Selenium WebDriver wrapper for .NET that simplifies web automation in UiPath Studio and .NET projects.

## What it does

- **Simple automation:** `Loc` locators, automatic waits, and a global delay between actions.
- **Anchors:** find an element relative to another, for dynamic tables and grids.
- **Files:** downloads and uploads through WebDriver BiDi.
- **Data:** extract HTML tables into a `DataTable`.
- **Page control:** zoom, scrolling, and Shadow DOM support.
- **UiPath ready:** runs as a .NET Invoke Code client in Studio, and can attach to a browser UiPath started.
- **Logging:** to a daily file or to Orchestrator.
- **AI agents:** an MCP server (`Ravelaso.UiPath.Selenium.Mcp`) to explore pages and discover locators.

## Install

```bash
dotnet add package Ravelaso.UiPath.Selenium
```

## Example

```csharp
using Ravelaso.UiPath.Selenium.Core;

var options = new BrowserOptions
{
    GlobalDelay = TimeSpan.FromSeconds(1),
    ElementWaitTimeout = TimeSpan.FromSeconds(10)
};

using var client = new RavelasoWebClient(WebBrowser.Edge, options);

client.Navigate("https://example.com/login");
client.Type(Loc.Id("username"), "user@example.com");
client.Click(Loc.Tag("button").Text("Sign in"));
client.WaitFor(Loc.Id("dashboard"), timeout: TimeSpan.FromSeconds(15));
```

Element methods take a `Loc` locator or an anchor. Pass `timeout:` by name, because the second positional parameter is the pre-action delay.

## Building from source

```bash
dotnet build -c Release
```

The package is written to `dist/`. By default it depends on `Selenium.WebDriver` and `Selenium.Support` from NuGet.

To bundle the Selenium runtime into the package, so it has no external Selenium dependency:

```bash
dotnet build -c Release -p:BundleSeleniumRuntime=true
```

## Documentation

- [Quick Start](docs/QUICKSTART.md): the full API, the configuration reference, anchors, downloads, uploads, tables, and logging.
- [MCP server](docs/MCP.md): setup and tools for the MCP server.

## Supported browsers

Chrome and Edge. Firefox is supported but not fully tested.

## License

MIT

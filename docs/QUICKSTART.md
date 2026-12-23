# Quick Start

This guide shows how to use `Ravelaso.UiPath.Selenium` with the current API. Examples use generic values so they can be adapted to your application.

Useful background: [Using AI Agents](https://www.selenium.dev/documentation/ai_agents/), [Finding Elements](https://www.selenium.dev/documentation/guides/finding_elements/), [Locator Strategies](https://www.selenium.dev/documentation/webdriver/elements/locators/), [Page Object Pattern](https://www.selenium.dev/documentation/test_practices/encouraged/page_object_models/).

## Contents

- [Public API at a glance](#public-api-at-a-glance)
- [Configuration](#configuration)

1. [Create a client](#1-create-a-client)
2. [Navigation and page information](#2-navigation-and-page-information)
3. [Locators](#3-locators)
4. [Clicking and typing](#4-clicking-and-typing)
5. [Reading values](#5-reading-values)
6. [Waits and checks](#6-waits-and-checks)
7. [Anchors](#7-anchors)
8. [Dynamic table example](#8-dynamic-table-example)
9. [Dropdowns](#9-dropdowns)
10. [Zoom](#10-zoom)
11. [Scrolling](#11-scrolling)
12. [Extracting tables](#12-extracting-tables)
13. [Downloads](#13-downloads)
14. [Uploads](#14-uploads)
15. [Shadow DOM](#15-shadow-dom)
16. [Screenshots and JavaScript](#16-screenshots-and-javascript)
17. [Timing options](#17-timing-options)
18. [Best practices](#18-best-practices)
19. [Troubleshooting](#19-troubleshooting)
20. [Logging](#20-logging)

## Public API at a glance

Element methods take a `Locator` (created with `Loc.*`) or an `AnchorLocator` (created with `Loc.Anchor(...)`). Selenium's `By` is internal to the library. If you need a raw Selenium object, use `client.Driver`.

Methods with timing parameters follow the same order: `(target, ..., beforeStepDelay?, timeout?)`. Pass `timeout` by name to avoid mixing it up with `beforeStepDelay`:

```csharp
client.WaitFor(Loc.Id("results"), timeout: TimeSpan.FromSeconds(10));
```

---

## Configuration

All settings live on `BrowserOptions`. Only the values you change need to be set; the rest keep these defaults:

```csharp
var options = new BrowserOptions
{
    WebBrowser = WebBrowser.Edge,
    Headless = false,
    GlobalDelay = TimeSpan.FromSeconds(1),
    ElementWaitTimeout = TimeSpan.FromSeconds(10)
};

using var client = new RavelasoWebClient(options);
```

### Browser and window

| Option | Default | Description |
|---|---|---|
| `WebBrowser` | `Edge` | Browser to launch: `Chrome`, `Edge`, or `Firefox` (Firefox is not fully tested). |
| `Headless` | `false` | Run without a visible window. |
| `Maximize` | `true` | Maximize on startup. Ignored when headless. |
| `StartMaximized` | `false` | Pass the `--start-maximized` launch flag. |
| `WindowWidth` / `WindowHeight` | `1920` / `1080` | Window size in pixels. |
| `WindowPosition` | `null` | Window position as `"x,y"`. |
| `BinaryPath` | `null` | Browser executable. `null` uses the default location. |
| `ExtraArguments` | empty list | Extra command-line arguments passed to the browser. |

### Timing

| Option | Default | Description |
|---|---|---|
| `GlobalDelay` | `5 seconds` | Pause before each action. Set to `TimeSpan.Zero` to disable. |
| `ElementWaitTimeout` | `10 seconds` | Default wait for methods that look for an element. |
| `PageLoadTimeout` | `60 seconds` | Maximum time for a page to load. |
| `ImplicitWait` | `0` | Selenium implicit wait. Leave at zero when using the library's waits. |
| `LaunchTimeout` | `10 seconds` | Time to wait for the debug port after launching the browser. |

### Attach and profile

| Option | Default | Description |
|---|---|---|
| `DebuggerAddress` | `null` | Attach to a running browser, for example `"localhost:9222"`. |
| `RemoteDebuggingPort` | `null` (9222) | Debug port used by `BrowserLauncher`. |
| `UserDataDir` | `null` | Profile folder. `null` uses a temporary folder. Chromium 136+ needs a non-default folder for remote debugging. |
| `Incognito` | `false` | Launch in incognito mode. |

### Network and security

| Option | Default | Description |
|---|---|---|
| `Proxy` | `null` | Proxy server, for example `"http://host:port"`. |
| `ProxyBypassList` | `null` | Comma-separated list of hosts that skip the proxy. |
| `AcceptInsecureCertificates` | `false` | Accept self-signed certificates. |
| `IgnoreCertificateErrors` | `false` | Ignore certificate errors. |
| `DisableWebSecurity` | `false` | Disable web security (CORS). |
| `UserAgent` | `null` | Override the User-Agent string. |

### Runtime

| Option | Default | Description |
|---|---|---|
| `DisableGpu` | `false` | Disable GPU acceleration. |
| `NoSandbox` | `false` | Disable the browser sandbox. |
| `DisableExtensions` | `false` | Disable browser extensions. |
| `DisableDownloadSecurityWarnings` | `false` | Experimental: skip SmartScreen and SafeBrowsing download prompts. |

### Selenium and downloads

| Option | Default | Description |
|---|---|---|
| `UseBiDi` | `true` | Enable WebDriver BiDi. Required for downloads and BiDi uploads. |
| `PageLoadStrategy` | `null` | Selenium page load strategy: `Normal`, `Eager`, or `None`. |
| `UnhandledPromptBehavior` | `null` | How Selenium handles unexpected alerts, for example `Accept` or `Dismiss`. |

### Logging

| Option | Default | Description |
|---|---|---|
| `EnableLog` | `true` | Turn library logging on or off for every destination. |
| `LogLevel` | `Debug` | Most detailed level written: `None`, `Error`, `Warn`, `Info`, `Debug`, or `Trace`. |
| `EnableFileLog` | `false` | Write a daily log file. |
| `LogDirectory` | `null` | Log folder. `null` uses `C:\Temp\Logs` on Windows. |
| `EnableUiPathLog` | `false` | Forward logs to Orchestrator. Pass the workflow's `Log` method to the constructor. See [Logging](#20-logging). |

## 1. Create a client

### Launch a browser for UiPath attach

Use `BrowserLauncher` to start Chrome or Edge with remote debugging enabled. Then create the client with the same `DebuggerAddress`.

```csharp
var options = new BrowserOptions
{
    WebBrowser = WebBrowser.Edge,
    DebuggerAddress = "localhost:9222",
    Maximize = true,
    GlobalDelay = TimeSpan.FromSeconds(1),
    ElementWaitTimeout = TimeSpan.FromSeconds(10)
};

var process = BrowserLauncher.Launch(options);

using var client = new RavelasoWebClient(options);

// UiPath can now attach to the same browser window.
// Use UiPath activities for standard automation.
// Use the client for anchors, downloads, zoom, and JavaScript-heavy interactions.
```

Notes:
- If the debug port is already open, `BrowserLauncher.Launch` returns `null`. To check first, call `BrowserLauncher.IsDebugPortOpen("localhost:9222")`.
- In UiPath, use **Use Application/Browser** with **Attach to running application**.
- The library and UiPath share the same browser session. Keep the browser process alive while both tools use it.

### Launch a new browser

```csharp
using Ravelaso.UiPath.Selenium.Core;

var options = new BrowserOptions
{
    Maximize = true,
    Headless = false,
    GlobalDelay = TimeSpan.FromSeconds(1),
    ElementWaitTimeout = TimeSpan.FromSeconds(10)
};

using var client = new RavelasoWebClient(WebBrowser.Edge, options);
```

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

Attaching is useful when the browser is already logged in or controlled by another tool.

### Closing the client

`Quit()` closes the browser and releases the driver. `Dispose()` calls `Quit()`, so `using` is enough. Both are safe to call more than once.

---

## 2. Navigation and page information

```csharp
client.Navigate("https://app.example.com");

string url = client.GetUrl();
string title = client.GetTitle();
string html = client.GetPageSource();
```

---

## 3. Locators

`Loc` is the entry point for building locators. Each factory returns a `Locator`.

```csharp
Loc.Id("username");
Loc.Name("password");
Loc.Class("btn-primary");        // whitespace-separated names require all classes
Loc.Tag("button");
Loc.Css("div.table-wrapper > button");
Loc.XPath("//button[@type='submit']");
Loc.LinkText("Sign in");
Loc.PartialLinkText("Sign");
Loc.Text("Save");                // element whose text contains the value
Loc.Attr("data-t-id", "submit"); // attribute equals the value
Loc.Of(LocatorType.Id, "username");   // dynamic strategy selection
```

### Chaining conditions

Chain conditions with `.And` (optional) or directly:

```csharp
client.Click(Loc.Tag("button").And.Class("primary").And.Attr("type", "submit"));
client.Click(Loc.Tag("a").Text("Sign in"));
```

### Regex locators

Use `Regex` wherever a locator accepts a string. The library selects candidates with a coarse selector and filters them in C#.

```csharp
using System.Text.RegularExpressions;

// Text
client.Click(Loc.Tag("p").Class("simplify-download__sniffer")
    .Text(new Regex(@"For Windows \d+/\d+ 64-bit")));

// Attribute value
client.Click(Loc.Tag("tr").Attr("data-id", new Regex(@"^ORD-\d+$")));

// Tag / Id / Class / Name
client.Click(Loc.Tag(new Regex("button|a")).Id(new Regex(@"^submit-\d+$")));

// Partial link text
client.Click(Loc.PartialLinkText(new Regex(@"download", RegexOptions.IgnoreCase)));
```

Tip: keep at least one literal condition (tag, class, id) to narrow the coarse selector and avoid scanning the whole DOM.

---

## 4. Clicking and typing

```csharp
client.Click(Loc.Id("login-button"));
client.Type(Loc.Id("username"), "user@example.com");
client.Type(Loc.Id("password"), "password");

// Type without clearing the field first
client.Type(Loc.Id("search"), "query", clear: false);

// Extended timeout for a slow button
client.Click(Loc.Tag("a").Attr("href", "/ap/"), timeout: TimeSpan.FromSeconds(30));

// Double-click (for example, a grid row that opens a detail page)
client.DoubleClick(Loc.Tag("span").Text("187.30"));

// Hover to reveal an element
client.Hover(Loc.Tag("div").Attr("data-t-id", "date-rangepicker-inputs"));
```

### JavaScript click

Use `ClickJs` when a normal click is intercepted by an overlay:

```csharp
client.ClickJs(Loc.Tag("button").Attr("data-action", "submit"));
```

### Hidden or intercepted elements

`ClickHidden` tries several strategies in sequence. Pass the element that reveals the hidden button as `hoverTarget`:

```csharp
var button = Loc.Tag("button").Attr("data-t-id", "clear-filter");
var container = Loc.Tag("div").Attr("data-t-id", "filter-panel");

client.ClickHidden(button, container);
```

`HoverAndClick` hovers the target with a real mouse movement and then clicks the button. It needs a hover target:

```csharp
client.HoverAndClick(
    Loc.Tag("button").Attr("data-t-id", "clear-datepicker"),
    Loc.Tag("div").Attr("data-t-id", "date-rangepicker-inputs"));
```

---

## 5. Reading values

```csharp
string title = client.GetText(Loc.Tag("h1").Class("ng-binding"));
string href = client.GetAttribute(Loc.Tag("a").Attr("data-t-id", "nav-link"), "href");
string value = client.GetAttribute(Loc.Id("username"), "value");
```

Both methods wait for the element using `ElementWaitTimeout`. Pass `timeout:` to override it for one call.

---

## 6. Waits and checks

```csharp
// Wait up to 10 seconds for an element to appear
bool loaded = client.WaitFor(Loc.Tag("h1").Text("Dashboard"), timeout: TimeSpan.FromSeconds(10));

if (!loaded)
    throw new TimeoutException("Dashboard did not load.");

// Immediate existence check (no wait)
bool hasError = client.Exists(Loc.Id("error-panel"));

// Existence check with a short wait
bool appeared = client.Exists(Loc.Id("toast"), timeout: TimeSpan.FromSeconds(3));

// Visibility check
bool isVisible = client.IsDisplayed(Loc.Id("submit-button"), timeout: TimeSpan.FromSeconds(5));
```

`WaitFor` returns `false` on timeout. `Click`, `Type`, and the other action methods throw when the element is not found.

---

## 7. Anchors

Anchors find an element relative to a stable reference element. Use them for dynamic tables, grids, and forms.

### Single anchor

```csharp
var title = Loc.Anchor(Loc.Class("tasks-container-title").Tag("div"))
    .Find(Loc.Tag("h1").Class("ng-binding"));

client.Click(title);
```

`Loc.Anchor(...)` returns an `AnchorLocator`. Nothing is searched until you pass it to a client method, call `Resolve(client)`, or call `WaitFor`/`Exists`.

### Chained anchors

Use several anchors when one reference is not enough. The target must be near all of them.

```csharp
var invoiceValue = Loc.Anchor(Loc.Text("Account 12345"))
    .Anchor(Loc.Text("Invoice 98765"))
    .Find(Loc.Text("-1,234.56"));

client.DoubleClick(invoiceValue);
```

### Regex anchors

```csharp
using System.Text.RegularExpressions;

var amount = Loc.Anchor(Loc.Tag("span").Text(new Regex(@"^\d{2}/\d{2}/\d{4}$")))
    .Find(Loc.Tag("span").Text(new Regex(@"^-?\d+\.\d{2}$")));

client.Click(amount);
```

### Search direction

By default, the anchor tries every direction. You can narrow it:

```csharp
var cell = Loc.Anchor(Loc.Text("Account 12345"))
    .Find(Loc.Tag("button").Class("download-button"))
    .SearchOrder(Direction.SameRow, Direction.Below);

// Only search to the right of the anchor
var next = Loc.Anchor(Loc.Text("Status"))
    .Find(Loc.Tag("span"))
    .ExactDirection(Direction.Right);
```

Available directions: `Right`, `Left`, `Below`, `Above`, `SameRow`, `SameContainer`, `Innermost`, `Anywhere`.

### Timeout for slow pages

```csharp
var element = Loc.Anchor(Loc.Text("Account 12345"))
    .Find(Loc.Tag("button").Class("action-button"))
    .WithTimeout(TimeSpan.FromMinutes(2));

client.Click(element);
```

### Resolving an anchor to a Locator

`Resolve(client)` returns a `Locator` that points to the matched element. Use it when you need the same element for several calls:

```csharp
var locator = client.ResolveAnchor(
    Loc.Anchor(Loc.Text("Account 12345")).Find(Loc.Tag("button").Class("download-button")));

client.Click(locator);
bool visible = client.IsDisplayed(locator);
```

### Waiting for an anchored element

`WaitFor` and `Exists` accept an `AnchorLocator` directly:

```csharp
bool appeared = client.WaitFor(
    Loc.Anchor(Loc.Tag("div").Class("notification-area"))
        .Find(Loc.Tag("a").Class("download-link").Text("Open download center")),
    timeout: TimeSpan.FromMinutes(2));

if (!appeared)
    throw new TimeoutException("Notification did not appear.");
```

### Methods that accept an anchor

Anchors work with these methods: `Click`, `ClickJs`, `ClickHidden`, `DoubleClick`, `Type`, `GetText`, `GetAttribute`, `IsDisplayed`, `WaitFor`, `Exists`, `DownloadFile`, `ExtractTable`, `Scroll`, and `ScrollTo`.

---

## 8. Dynamic table example

This pattern is useful when rows move or change every day.

```csharp
client.Navigate("https://app.example.com/reports");

// Select the download button in the row that contains both values.
var downloadButton = Loc.Anchor(Loc.Text("Account 12345"))
    .Anchor(Loc.Text("02/11/2026 02:02"))
    .Find(Loc.Tag("button").Class("download-button"));

client.Click(downloadButton);
```

The anchor system searches the row that contains both reference values and resolves the matching target.

---

## 9. Dropdowns

`Select` and `SelectByIndex` work with native `<select>` elements:

```csharp
bool selected = client.Select(Loc.Id("country"), "Mexico");   // matches value or visible text
bool byIndex = client.SelectByIndex(Loc.Id("country"), 2);    // 0-based index
```

Both return `false` when no option matches.

---

## 10. Zoom

Zoom out to fit wide tables into the viewport:

```csharp
// 0.8 = 80%
client.SetZoom(0.8);

// Reset to 100%
client.ResetZoom();
```

`SetZoom` and `ResetZoom` wait 3 seconds after zooming so the page can re-layout. Change this with the `timeout` parameter.

---

## 11. Scrolling

```csharp
using Ravelaso.UiPath.Selenium.Core;

// Scroll by pixels (auto-detects the best scrollable container)
client.Scroll(ScrollDirection.Down, 500);
client.Scroll(ScrollDirection.Right, 300);

// Scroll a specific container
client.Scroll(ScrollDirection.Right, 600, Loc.Css("div.table-wrapper"));

// Scroll until an element is visible (throws NoSuchElementException on timeout)
client.ScrollTo(ScrollDirection.Down, Loc.Id("targetRow"), timeout: TimeSpan.FromSeconds(10));

// Scroll a container until a target inside it is visible
client.ScrollTo(ScrollDirection.Down, Loc.Id("targetRow"), Loc.Css("div.table-wrapper"));

// Inspect scrollable containers
foreach (var s in client.GetScrollables())
    Console.WriteLine($"{s.Index}: {s.Tag} {s.ClassName} {s.ClientWidth}x{s.ClientHeight}");
```

`Scroll` returns `false` when the container cannot be found. `ScrollDirection` values: `Down`, `Up`, `Left`, `Right`.

---

## 12. Extracting tables

```csharp
var options = new TableExtractionOptions()
    .WithHasHeader(false)
    .Column("Date", typeof(DateTime))
    .Column("Camera", typeof(string))
    .Column("Starting", typeof(int))
    .Column("Ending", typeof(int))
    .Column("Batch", typeof(int));

var data = client.ExtractTable(Loc.XPath("/html/body/table[2]"), options);

// Append more tables into the same DataTable
for (int i = 3; i <= 10; i++)
    client.ExtractTable(Loc.XPath($"/html/body/table[{i}]"), data, options);

Console.WriteLine($"Total rows: {data.Rows.Count}");
```

A table can also be extracted from an anchor, for example `client.ExtractTable(Loc.Anchor(...).Find(...), options)`.

Other `TableExtractionOptions` settings:
- `HeaderRow(int index)`: use a specific row as the header.
- `Names(params string[] names)`: set column names directly.
- `WithCulture(CultureInfo)`: parse numbers and dates with a specific culture.
- `WithStrict(bool)`: throw when a value cannot be converted to its column type. By default the value is stored as null.
- `WithIncludeFooter(bool)`: include footer rows.

Tables can also be appended into a pre-built `DataTable`, for example one created with UiPath "Build Data Table".

---

## 13. Downloads

`DownloadFile` clicks the element that triggers the download and saves the file to the final destination path. It uses WebDriver BiDi, so `BrowserOptions.UseBiDi` must stay `true` (the default).

```csharp
var downloadButton = Loc.Anchor(Loc.Text("Account 12345"))
    .Find(Loc.Tag("button").Class("download-button"));

string savedPath = client.DownloadFile(
    downloadButton,
    @"C:\Automation\report.xlsx",
    fileWatcherTimeout: TimeSpan.FromMinutes(2));

Console.WriteLine($"Downloaded: {savedPath}");
```

- `fileWatcherTimeout` limits only the wait for the downloaded file. It defaults to 10 minutes.
- Finding the download button uses `ElementWaitTimeout`.
- By default the download fails if a file with the suggested name already exists in the destination folder. Pass `overwrite: true` to replace it:

```csharp
client.DownloadFile(Loc.Id("export"), @"C:\Automation\report.xlsx", overwrite: true);
```

Use `DownloadFileAsync` when you need cancellation support:

```csharp
string path = await client.DownloadFileAsync(
    Loc.Id("export"),
    @"C:\Automation\report.xlsx",
    cancellationToken: token);
```

Download progress and errors are written to the log file. See [Logging](#20-logging).

---

## 14. Uploads

`UploadFile` sets a file on an `<input type="file">`. It tries, in order:

1. BiDi `input.fileDialogOpened` + `input.setFiles`
2. BiDi `input.setFiles` for an already-located `<input type="file">`
3. Classic Selenium `SendKeys` with visibility handling

```csharp
client.UploadFile(
    Loc.Css("input[type='file']"),
    @"C:\Automation\report.xlsx");
```

Use `UploadFileAsync` when you need cancellation support:

```csharp
await client.UploadFileAsync(Loc.Css("input[type='file']"), @"C:\Automation\report.xlsx", cancellationToken: token);
```

---

## 15. Shadow DOM

The client searches light DOM and open Shadow DOM roots automatically, so the same locators work inside Web Components:

```csharp
client.Click(Loc.Tag("button").Attr("data-testid", "shadow-submit"));
```

To target the host element explicitly, use the shadow DOM methods:

```csharp
// Find an element inside a Web Component's shadow root
var link = client.FindInShadowRoot(
    Loc.Css("alusta-navigation"),
    Loc.Tag("a").Attr("href", "/ap/"));

Console.WriteLine(link.Text);

// Check it without throwing
bool exists = client.ExistsInShadowRoot(
    Loc.Css("alusta-navigation"),
    Loc.Tag("a").Attr("href", "/ap/"));

// Click it
client.ClickShadow(
    Loc.Css("alusta-navigation"),
    Loc.Tag("a").Attr("href", "/ap/"));
```

`Click(IWebElement)` clicks an element you already have, for example one returned by `FindInShadowRoot`.

---

## 16. Screenshots and JavaScript

```csharp
string screenshotPath = client.Screenshot(@"C:\Automation\screenshot.png");
Console.WriteLine(screenshotPath);

// Run JavaScript on the page; returns the script's return value
object? title = client.ExecuteScript("return document.title;");
```

For anything the wrapper does not cover, use the underlying Selenium driver:

```csharp
IWebDriver raw = client.Driver;
```

---

## 17. Timing options

Every method that waits takes two optional timing parameters, in this order:

| Parameter | Meaning | Default |
|---|---|---|
| `beforeStepDelay` | Pause before the action runs | `GlobalDelay` |
| `timeout` | How long to wait for the element | `ElementWaitTimeout` |

Methods that only check (`Exists`, `IsDisplayed`) do not wait unless you pass `timeout`. Pass `timeout` by name so it is never read as the delay.

---

## 18. Best practices

- Prefer `Loc.Text(...)`, `Loc.Attr(...)`, or chained `Loc` conditions over fragile XPath.
- Use anchors for dynamic tables instead of row indexes.
- Use `Exists` or `WaitFor` before conditional flows.
- Use `timeout:` for slow or asynchronous pages.
- Call `SetZoom` before resolving anchors on very wide tables.
- Keep download destinations explicit and outside browser profile folders.
- Use `ClickJs` or `ClickHidden` only when normal clicks are intercepted.

---

## 19. Troubleshooting

### Anchor throws `NoSuchElementException`
- Check that the anchor text exactly matches the rendered text.
- Use `Loc.Text(...)` instead of `Loc.Tag("span").Text(...)` when the tag varies.
- Increase the timeout with `WithTimeout`.
- For chained anchors, make sure all reference values are in the same row or container.

### Download fails
- `DownloadFile` uses WebDriver BiDi, so `UseBiDi` must be `true` and the browser must be able to complete the download.
- Make sure the destination directory can be created.
- Increase `fileWatcherTimeout` for large files.
- Check the log file (see [Logging](#20-logging)) for the browser's download events and the folder contents at the time of failure.
- Firefox support has not been tested.

### Element is not found
- Increase `ElementWaitTimeout`.
- Check whether the element is inside an iframe. Only open Shadow DOM roots are searched automatically.
- Verify the locator with `Exists` before clicking.

### A timeout is ignored or applied as a delay
- Pass `timeout:` by name. The second positional parameter of most methods is `beforeStepDelay`.

---

## 20. Logging

The library writes its own logs to the console. Optionally to a daily file (`ravelaso-yyyyMMdd.log`) and to Orchestrator. Studio shows console output only during a run, and Orchestrator doesn't store it, so the file is the record to check on a VDE. Selenium's own logs are not part of this; Selenium keeps its default behavior.

- **Default folder**: `C:\Temp\Logs` on Windows, or `<temp>/Logs` on other platforms.
- **Line format**: `yyyy-MM-dd HH:mm:ss.fff [LEVEL] message`.
- **What is logged**: client creation (`CREATE`) and quit (`QUIT`), each with a short client ID so you can match them in a day's file. Also each client action (click, type, navigate, download, upload) with its locator or URL, element lookups with the time taken, and failures with their exception. Typed text is never logged.

```csharp
var options = new BrowserOptions
{
    EnableLog = true,                            // false turns off all library output (console, file, Orchestrator)
    LogLevel = RavelasoLogLevel.Debug,           // None, Error, Warn, Info, Debug (default), Trace. Applies to every destination

    EnableFileLog = true,                        // Write library logs to a daily file (default: false)
    LogDirectory = @"D:\Automation\Logs",        // null uses the default folder

    EnableUiPathLog = false                      // true forwards library logs to Orchestrator (see below)
};

using var client = new RavelasoWebClient(WebBrowser.Edge, options);
```

`LogLevel` drops lines more detailed than the chosen level for every destination. The console is on by default, and the file is off until you set `EnableFileLog = true`. `EnableLog = false` turns off all of them.

**Orchestrator logs (coded workflows).** Set `EnableUiPathLog = true` and pass the workflow's `Log` method to the constructor. Library lines then appear in the Robot's execution log, and therefore in Orchestrator:

```csharp
public class Main : CodedWorkflow
{
    [Workflow]
    public void Execute()
    {
        var options = new BrowserOptions { EnableUiPathLog = true };
        using var client = new RavelasoWebClient(WebBrowser.Edge, options, Log);

        client.Navigate("https://example.com/login");
    }
}
```

`Debug` and `Trace` lines are sent as `Trace`, so they appear in Orchestrator only when logging is set to Verbose. Messages are truncated at 10,000 characters. Orchestrator adds its own timestamps, so those are not included in the message. If `EnableUiPathLog` is `true` but `Log` is not passed, the library logs one warning and sends nothing to Orchestrator.

Log settings are process-wide. The last client created applies its settings to the whole process.

You can also write your own lines to the same file:

```csharp
RavelasoLog.Trace("Detailed step information");
RavelasoLog.Debug("Element lookup details");
RavelasoLog.Info("Invoice batch started");
RavelasoLog.Warn("Retrying login");
RavelasoLog.Error("Export failed", exception);
```

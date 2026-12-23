# Quick Start

This guide shows the most common ways to use `Ravelaso.UiPath.Selenium` with the current API. All examples use generic values so they can be adapted to your own application.


## Some Tips


[Using AI Agents](https://www.selenium.dev/documentation/ai_agents/)

[Finding Elements](https://www.selenium.dev/documentation/guides/finding_elements/)

[Locator Strategies](https://www.selenium.dev/documentation/webdriver/elements/locators/)

[Page Object Pattern](https://www.selenium.dev/documentation/test_practices/encouraged/page_object_models/)


## 1. Create a client

### Launch a browser for UiPath attach

Use `BrowserLauncher` to start Chrome or Edge with remote debugging enabled. Then create the normal client using the same `DebuggerAddress`.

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
// Use client for difficult steps such as anchors, downloads, zoom, or JavaScript-heavy interactions.
```

Notes:
- If the debug port is already open, `BrowserLauncher.Launch` returns `null`.
- In UiPath, use **Use Application/Browser** with **Attach to running application**.
- The library and UiPath share the same browser session.
- Keep the browser process alive while both tools are using it.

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

## 2. Basic locators

```csharp
client.Navigate("https://app.example.com");

// Simple locators
client.Click(Loc.Id("login-button"));
client.Type(Loc.Id("username"), "user@example.com");
client.Type(Loc.Id("password"), "password");

// Chained conditions
client.Click(Loc.Tag("button").And.Class("primary").And.Attr("type", "submit"));

// Text-based locator
client.Click(Loc.Tag("a").Text("Sign in"));
```

## 2.1 Regex locators

Use `Regex` wherever a locator accepts a string. The library evaluates a coarse selector with Selenium and filters candidates in C#.

```csharp
// Text
client.Click(Loc.Tag("p").Class("simplify-download__sniffer")
    .Text(new Regex(@"For Windows \d+/\d+ 64-bit")));

// Attribute value
client.Click(Loc.Tag("tr").Attr("data-id", new Regex(@"^ORD-\d+$")));

// Tag / Id / Class / Name
client.Click(Loc.Tag(new Regex("button|a")).Id(new Regex(@"^submit-\d+$")));

// Partial link text
client.Click(Loc.PartialLinkText(new Regex(@"download", RegexOptions.IgnoreCase)));

// Anchor with regex
var cell = client.CreateAnchor(Loc.Tag("span").Text(new Regex(@"^\d{2}/\d{2}/\d{4}$")))
    .Find(Loc.Tag("span").Text(new Regex(@"^-?\d+\.\d{2}$")))
    .Resolve();
```

Tip: keep at least one literal condition (tag, class, id) to narrow the coarse selector and avoid scanning the whole DOM.

`Locator` implicitly converts to Selenium `By`, so it can be used directly with client methods.

## 3. Waits and conditional checks

```csharp
// Wait up to 10 seconds for an element to appear
bool loaded = client.WaitFor(Loc.Tag("h1").Text("Dashboard"), TimeSpan.FromSeconds(10));

if (!loaded)
    throw new TimeoutException("Dashboard did not load.");

// Immediate existence check
bool hasError = client.Exists(Loc.Id("error-panel"), null, TimeSpan.Zero);

// Check visibility
bool isVisible = client.IsDisplayed(Loc.Id("submit-button"), null, TimeSpan.FromSeconds(5));
```

## 4. Anchors

Anchors find an element relative to a stable reference element. This is useful for dynamic tables, grids, and forms.

### Single anchor

```csharp
var title = Loc.Anchor(Loc.Class("tasks-container-title").Tag("div"))
    .Find(Loc.Tag("h1").Class("ng-binding"));

client.Click(title);
```

### Chained anchors

Use multiple anchors when one reference is not enough.

```csharp
var invoiceValue = Loc.Anchor(Loc.Text("Account 12345"))
    .Anchor(Loc.Text("Invoice 98765"))
    .Find(Loc.Text("-1,234.56"));

client.DoubleClick(invoiceValue);
```

### Wait for an anchored element

`WaitFor` and `Exists` accept an `AnchorLocator`, so you do not need to call `Resolve()` first.

```csharp
bool appeared = client.WaitFor(
    Loc.Anchor(Loc.Tag("div").Class("notification-area"))
        .Find(Loc.Tag("a").Class("download-link").Text("Open download center")),
    TimeSpan.FromMinutes(2));

if (!appeared)
    throw new TimeoutException("Notification did not appear.");
```

### Timeout for slow pages

```csharp
var element = Loc.Anchor(Loc.Text("Account 12345"))
    .Find(Loc.Tag("button").Class("action-button"))
    .WithTimeout(TimeSpan.FromMinutes(2));
```

## 5. Dynamic table example

This pattern is useful when rows move or change every day.

```csharp
client.Navigate("https://app.example.com/reports");

// Select the download button in the row containing both values.
var downloadButton = Loc.Anchor(Loc.Text("Account 12345"))
    .Anchor(Loc.Text("02/11/2026 02:02"))
    .Find(Loc.Tag("button").Class("download-button"));

client.Click(downloadButton);
```

The anchor system searches the row containing both reference values and resolves the matching target.

## 6. Clicking difficult elements

### JavaScript click

```csharp
client.ClickJs(Loc.Tag("button").Attr("data-action", "submit"));
```

### Hidden or intercepted element

```csharp
var button = Loc.Tag("button").Attr("data-t-id", "clear-filter");
var container = Loc.Tag("div").Attr("data-t-id", "filter-panel");

client.ClickHidden(button, container);
```

## 7. Forms and filters

```csharp
client.Click(Loc.Tag("button").Class("advanced-search").Text("Advanced search"));

client.Type(Loc.Tag("input").Id("startDate"), "01/10/2026");
client.Type(Loc.Tag("input").Id("endDate"), "31/10/2026");

client.Click(Loc.Tag("button").Class("search-button").Text("Search"));
```

## 8. Zooming wide tables

```csharp
// Zoom out to fit more columns into the viewport
client.SetZoom(0.8);

// Reset to normal zoom
client.ResetZoom();
```

`SetZoom` and `ResetZoom` apply a short delay by default so the page can re-layout before the next action.

## 9. Scrolling

```csharp
using Ravelaso.UiPath.Selenium.Core;

// Scroll by pixels (auto-detects the best scrollable container)
client.Scroll(ScrollDirection.Down, 500);
client.Scroll(ScrollDirection.Right, 300);

// Scroll a specific container
client.Scroll(ScrollDirection.Right, 600, Loc.Css("div.table-wrapper"));

// Scroll until an element is visible (throws NoSuchElementException on timeout)
client.ScrollTo(ScrollDirection.Down, Loc.Id("targetRow"), timeout: TimeSpan.FromSeconds(10));

// Inspect scrollable containers
foreach (var s in client.GetScrollables())
    Console.WriteLine($"{s.Index}: {s.Tag} {s.ClassName} {s.ClientWidth}x{s.ClientHeight}");
```

## 10. Extracting tables

```csharp
var options = new TableExtractionOptions()
    .WithHasHeader(false)
    .Column("Date", typeof(DateTime))
    .Column("Camera", typeof(string))
    .Column("Starting", typeof(int))
    .Column("Ending", typeof(int))
    .Column("Batch", typeof(int));

var data = client.ExtractTable(Loc.XPath("/html/body/table[2]"), options);

for (int i = 3; i <= 10; i++)
    client.ExtractTable(Loc.XPath($"/html/body/table[{i}]"), data, options);

Console.WriteLine($"Total rows: {data.Rows.Count}");
```

Tables can also be appended into a pre-built `DataTable` (e.g. from UiPath "Build Data Table").
## 11. Downloads

`DownloadFile` downloads a file triggered by an element and saves it to the final destination path.

```csharp
var downloadButton = Loc.Anchor(Loc.Text("Account 12345"))
    .Find(Loc.Tag("button").Class("download-button"));

string savedPath = client.DownloadFile(
    downloadButton,
    @"C:\Automation\report.xlsx",
    null,
    fileWatcherTimeout: TimeSpan.FromMinutes(2));

Console.WriteLine($"Downloaded: {savedPath}");
```

`DownloadFile` uses WebDriver BiDi to trigger the browser download and save it to the final destination path. `fileWatcherTimeout` limits only the wait for the downloaded file and defaults to 10 minutes. Locating the download button uses `ElementWaitTimeout`.

By default, the download fails if a file with the suggested name already exists in the destination folder. Pass `overwrite: true` to delete the existing destination file before clicking:

```csharp
client.DownloadFile(downloadButton, @"C:\Automation\report.xlsx", overwrite: true);
```

Download progress and errors are written to the log file. See section 17.

## 12. Uploads

`UploadFile` uploads a file using a locator. It tries, in order:

1. BiDi `input.fileDialogOpened` + `input.setFiles`
2. BiDi `input.setFiles` for an already-located `<input type="file">`
3. Classic Selenium `SendKeys` with visibility handling

```csharp
client.UploadFile(
    Loc.Css("input[type='file']"),
    @"C:\Automation\report.xlsx");
```

Use `UploadFileAsync` when you need cancellation support.

## 13. Screenshots

```csharp
string screenshotPath = client.Screenshot(@"C:\Automation\screenshot.png");
Console.WriteLine(screenshotPath);
```

## 14. Shadow DOM

The client automatically searches light DOM and open Shadow DOM roots for supported operations.

```csharp
client.Click(Loc.Tag("button").Attr("data-testid", "shadow-submit"));
```

## 15. Best practices

- Prefer `Loc.Text(...)` or chained `Loc` conditions over fragile XPath.
- Use anchors for dynamic tables instead of row indexes.
- Use `Exists` or `WaitFor` before conditional flows.
- Use `WithTimeout` for slow or asynchronous pages.
- Use `SetZoom` before resolving anchors on very wide tables.
- Keep download destinations explicit and outside browser profile folders.
- Use `ClickJs` or `ClickHidden` only when normal clicks are intercepted.

## 16. Common troubleshooting

### Anchor throws `NoSuchElementException`
- Check that the anchor text exactly matches the rendered text.
- Try `Loc.Text(...)` instead of `Loc.Tag("span").Text(...)` when the tag varies.
- Increase the timeout with `WithTimeout`.
- For multi-anchor chains, ensure all reference values are in the same row or container.

### Download fails
- `DownloadFile` uses WebDriver BiDi; the browser must be able to complete the download.
- Make sure the destination directory can be created.
- Increase `fileWatcherTimeout` for large files.
- Check the log file (section 17) for the browser's download events and the folder contents at the time of failure.
- Firefox support not tested.

### Element is not found
- Increase `ElementWaitTimeout`.
- Check whether the element is inside a Shadow DOM or iframe.
- Verify the locator with `Exists` before clicking.

## 17. Logging

The library writes its own logs to the console, to a daily file (`ravelaso-yyyyMMdd.log`), and optionally to Orchestrator. Studio shows console output only during a run, and Orchestrator doesn't store it, so the file is the record to check on a VDE. Selenium's own logs are not part of this; Selenium keeps its default behavior.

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
RavelasoLog.Info("Invoice batch started");
RavelasoLog.Warn("Retrying login");
RavelasoLog.Error("Export failed", exception);
```

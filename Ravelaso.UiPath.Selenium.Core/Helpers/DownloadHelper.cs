using System.Net;
using System.Text.RegularExpressions;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Edge;
using OpenQA.Selenium.BiDi;
using OpenQA.Selenium.BiDi.Browser;
using OpenQA.Selenium.BiDi.BrowsingContext;

// ReSharper disable CheckNamespace
namespace Ravelaso.UiPath.Selenium.Core;

internal static class DownloadHelper
{
    private static readonly TimeSpan WatcherPollInterval = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan EventGracePeriod = TimeSpan.FromSeconds(2);

    public static string? TryGetDownloadUrl(IWebDriver driver, IWebElement element)
    {
        foreach (var attr in new[] { "href", "data-href", "data-url", "data-download-url", "data-src", "data-file" })
        {
            try
            {
                var value = element.GetAttribute(attr);
                if (!string.IsNullOrWhiteSpace(value))
                    return value.Trim();
            }
            catch
            {
                // Ignore attribute access failures and continue.
            }
        }

        // Some download controls store the URL inside an onclick handler.
        try
        {
            var onclick = element.GetAttribute("onclick");
            if (!string.IsNullOrWhiteSpace(onclick))
            {
                var match = Regex.Match(onclick, @"['""]([^'""]+)['""]");
                if (match.Success)
                {
                    var value = match.Groups[1].Value.Trim();
                    if (value.Contains('/') || value.Contains('?') || value.Contains('.'))
                        return value;
                }
            }
        }
        catch
        {
            // Ignore onclick parsing failures.
        }

        return null;
    }

    public static void DownloadHttp(IWebDriver driver, string url, string destinationPath, TimeSpan timeout)
    {
        if (string.IsNullOrWhiteSpace(url))
            throw new ArgumentException("URL cannot be empty.", nameof(url));
        if (string.IsNullOrWhiteSpace(destinationPath))
            throw new ArgumentException("Destination path cannot be empty.", nameof(destinationPath));

        if (!Uri.IsWellFormedUriString(url, UriKind.Absolute))
        {
            url = new Uri(new Uri(driver.Url), url).AbsoluteUri;
        }

        var effectiveTimeout = timeout > TimeSpan.Zero ? timeout : TimeSpan.FromSeconds(60);

        using var handler = new HttpClientHandler();
        handler.UseCookies = true;
        handler.CookieContainer = new CookieContainer();
        handler.AutomaticDecompression = DecompressionMethods.All;

        CopyCookies(driver, handler.CookieContainer);

        using var http = new HttpClient(handler);
        http.Timeout = effectiveTimeout;

        var userAgent = GetUserAgent(driver);
        if (!string.IsNullOrWhiteSpace(userAgent))
        {
            try { http.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent); }
            catch { /* Ignore invalid user-agent values. */ }
        }

        using var response = http.GetAsync(url).GetAwaiter().GetResult();
        response.EnsureSuccessStatusCode();

        var parent = Path.GetDirectoryName(destinationPath);
        if (!string.IsNullOrWhiteSpace(parent))
            Directory.CreateDirectory(parent);

        using var input = response.Content.ReadAsStreamAsync().GetAwaiter().GetResult();
        using var output = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None);
        input.CopyTo(output);
    }
    //
    // internal static async Task<string> DownloadViaBiDiAsync(
    //     IWebDriver driver,
    //     IBiDi bidi,
    //     IWebElement downloadButton,
    //     string destinationPath,
    //     CancellationToken cancellationToken = default)
    // {
    //     if (driver is not (ChromeDriver or EdgeDriver))
    //         throw new NotSupportedException("BiDi downloads require Chrome or Edge.");
    //
    //     if (downloadButton == null)
    //         throw new ArgumentNullException(nameof(downloadButton));
    //     if (string.IsNullOrWhiteSpace(destinationPath))
    //         throw new ArgumentException("Destination path cannot be empty.", nameof(destinationPath));
    //
    //     var fullDestination = Path.GetFullPath(destinationPath);
    //     var targetDir = Path.GetDirectoryName(fullDestination);
    //     if (string.IsNullOrWhiteSpace(targetDir))
    //         targetDir = Environment.CurrentDirectory;
    //
    //     Directory.CreateDirectory(targetDir);
    //     Console.WriteLine($"[BiDi Download] Started. Target folder: {targetDir}");
    //
    //     var beforeFiles = new HashSet<string>(
    //         Directory.GetFiles(targetDir),
    //         StringComparer.OrdinalIgnoreCase);
    //
    //     try
    //     {
    //         await bidi.Browser.SetDownloadBehaviorAsync(
    //             new DownloadBehaviorAllowed(targetDir),
    //             new SetDownloadBehaviorOptions(),
    //             cancellationToken).ConfigureAwait(false);
    //     }
    //     catch (Exception ex)
    //     {
    //         throw new InvalidOperationException("Unable to configure BiDi download behavior.", ex);
    //     }
    //
    //     Console.WriteLine("[BiDi Download] Download behavior configured.");
    //
    //     try
    //     {
    //         var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
    //         string? expectedDownloadId = null;
    //         string? expectedFileName = null;
    //
    //     await using var beginSubscription =
    //         await bidi.BrowsingContext.DownloadWillBegin.SubscribeAsync(e =>
    //         {
    //             expectedDownloadId = e.Download.Id;
    //             expectedFileName = e.SuggestedFilename;
    //
    //             Console.WriteLine($"[BiDi Download] WillBegin: id={e.Download.Id}, file={e.SuggestedFilename}, url={e.Url}");
    //
    //                         }, cancellationToken).ConfigureAwait(false);
    //
    //     await using var endSubscription =
    //         await bidi.BrowsingContext.DownloadEnd.SubscribeAsync(e =>
    //         {
    //             var complete = e as DownloadCompleteEventArgs;
    //             var canceled = e as DownloadCanceledEventArgs;
    //
    //             var downloadId = complete?.Download.Id ?? canceled?.Download.Id;
    //             if (expectedDownloadId is not null &&
    //                 downloadId is not null &&
    //                 downloadId != expectedDownloadId)
    //             {
    //                 return;
    //             }
    //
    //             
    //             Console.WriteLine($"[BiDi Download] End: status={(complete != null ? "completed" : "canceled")}, path={complete?.Filepath}");
    //
    //             if (complete != null)
    //             {
    //                 completion.TrySetResult(complete.Filepath ?? string.Empty);
    //             }
    //             else if (canceled != null)
    //             {
    //                 completion.TrySetException(
    //                     new OperationCanceledException("Download was canceled."));
    //             }
    //         }, cancellationToken).ConfigureAwait(false);
    //
    //     Console.WriteLine("[BiDi Download] Clicking download button.");
    //     downloadButton.Click();
    //
    //     using var cancellationRegistration = cancellationToken.Register(() =>
    //         completion.TrySetCanceled(cancellationToken));
    //
    //     var downloadedPath = await completion.Task.ConfigureAwait(false);
    //     Console.WriteLine($"[BiDi Download] Completion event received. Path: {downloadedPath}");
    //
    //     if (string.IsNullOrWhiteSpace(downloadedPath) || !File.Exists(downloadedPath))
    //     {
    //         if (!string.IsNullOrWhiteSpace(expectedFileName))
    //         {
    //             var suggestedPath = Path.Combine(
    //                 targetDir,
    //                 Path.GetFileName(expectedFileName));
    //
    //             if (File.Exists(suggestedPath))
    //             {
    //                 downloadedPath = suggestedPath;
    //                 Console.WriteLine($"[BiDi Download] Using suggested file name: {downloadedPath}");
    //             }
    //         }
    //
    //         if (string.IsNullOrWhiteSpace(downloadedPath) || !File.Exists(downloadedPath))
    //         {
    //             downloadedPath = Directory.GetFiles(targetDir)
    //                 .Where(f => !beforeFiles.Contains(f))
    //                 .OrderByDescending(File.GetLastWriteTimeUtc)
    //                 .FirstOrDefault();
    //         }
    //
    //         if (string.IsNullOrWhiteSpace(downloadedPath) || !File.Exists(downloadedPath))
    //         {
    //             downloadedPath = Directory.GetFiles(targetDir)
    //                 .OrderByDescending(File.GetLastWriteTimeUtc)
    //                 .FirstOrDefault();
    //         }
    //
    //         if (string.IsNullOrWhiteSpace(downloadedPath) || !File.Exists(downloadedPath))
    //         {
    //             Console.WriteLine("[BiDi Download] BiDi did not expose a usable path; using newest file in target folder.");
    //
    //             throw new TimeoutException(
    //                 "Download did not complete. " +
    //                 $"Target folder: {targetDir}.");
    //         }
    //
    //     }
    //
    //     Console.WriteLine($"[BiDi Download] Final file: {fullDestination}");
    //
    //     if (!string.Equals(downloadedPath, fullDestination, StringComparison.OrdinalIgnoreCase))
    //     {
    //         try
    //         {
    //             if (File.Exists(fullDestination))
    //                 File.Delete(fullDestination);
    //         }
    //         catch (IOException)
    //         {
    //             // Destination may be locked; let File.Move report the final error.
    //         }
    //
    //         File.Move(downloadedPath, fullDestination, overwrite: true);
    //     }
    //
    //     return fullDestination;
    //     }
    //     finally
    //     {
    //         try
    //         {
    //             await bidi.Browser.SetDownloadBehaviorAsync(
    //                 DownloadBehavior.Default,
    //                 new SetDownloadBehaviorOptions(),
    //                 cancellationToken).ConfigureAwait(false);
    //         }
    //         catch
    //         {
    //             // Best-effort restore of the browser's default download behavior.
    //         }
    //     }
    // }

    // internal static async Task<string> DownloadFileFetchAsync(
    //     IWebDriver driver,
    //     IBiDi bidi,
    //     IWebElement downloadButton,
    //     string destinationPath,
    //     CancellationToken cancellationToken = default,
    //     TimeSpan? timeout = null)
    // {
    //     if (driver is not (ChromeDriver or EdgeDriver))
    //         throw new NotSupportedException("BiDi downloads require Chrome or Edge.");
    //
    //     if (downloadButton == null)
    //         throw new ArgumentNullException(nameof(downloadButton));
    //     if (string.IsNullOrWhiteSpace(destinationPath))
    //         throw new ArgumentException("Destination path cannot be empty.", nameof(destinationPath));
    //
    //     var fullDestination = Path.GetFullPath(destinationPath);
    //     var targetDir = Path.GetDirectoryName(fullDestination);
    //     if (string.IsNullOrWhiteSpace(targetDir))
    //         targetDir = Environment.CurrentDirectory;
    //     Directory.CreateDirectory(targetDir);
    //
    //     var effectiveTimeout = timeout ?? TimeSpan.FromSeconds(60);
    //     if (effectiveTimeout <= TimeSpan.Zero)
    //         effectiveTimeout = TimeSpan.FromSeconds(60);
    //
    //     var captureTimeout = TimeSpan.FromSeconds(10);
    //     if (captureTimeout > effectiveTimeout)
    //         captureTimeout = effectiveTimeout;
    //
    //     Console.WriteLine($"[DownloadFetch] Started. Destination: {fullDestination}");
    //
    //     if (bidi == null)
    //         throw new NotSupportedException("BiDi is required to capture the download URL.");
    //
    //     var capturedUrl = (string?)null;
    //     var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
    //
    //     try
    //     {
    //         await bidi.Browser.SetDownloadBehaviorAsync(
    //             new DownloadBehaviorDenied(),
    //             new SetDownloadBehaviorOptions(),
    //             cancellationToken).ConfigureAwait(false);
    //     }
    //     catch (Exception ex)
    //     {
    //         throw new InvalidOperationException("Unable to configure BiDi download behavior.", ex);
    //     }
    //
    //     await using var subWillBegin = await bidi.BrowsingContext.DownloadWillBegin.SubscribeAsync(e =>
    //     {
    //         if (!string.IsNullOrWhiteSpace(e.Url))
    //         {
    //             Console.WriteLine($"[DownloadFetch] downloadWillBegin: {e.Url}");
    //             // Do not use the blob URL for fetching; wait for the network URL.
    //         }
    //     }, cancellationToken).ConfigureAwait(false);
    //
    //     await using var subBeforeRequest = await bidi.Network.BeforeRequestSent.SubscribeAsync(e =>
    //     {
    //         var url = e.Request.Url;
    //         if (string.IsNullOrWhiteSpace(url))
    //             return;
    //         if (url.StartsWith("edge://", StringComparison.OrdinalIgnoreCase) ||
    //             url.StartsWith("chrome://", StringComparison.OrdinalIgnoreCase) ||
    //             url.StartsWith("blob:", StringComparison.OrdinalIgnoreCase))
    //             return;
    //         if (!url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
    //             return;
    //
    //         if (capturedUrl == null)
    //         {
    //             capturedUrl = url;
    //             Console.WriteLine($"[DownloadFetch] Captured download URL: {url}");
    //             completion.TrySetResult(url);
    //         }
    //     }, cancellationToken).ConfigureAwait(false);
    //
    //     try
    //     {
    //         Console.WriteLine("[DownloadFetch] Clicking download button.");
    //         downloadButton.Click();
    //
    //         Console.WriteLine($"[DownloadFetch] Waiting for download URL (capture timeout: {captureTimeout}).");
    //         using var reg = cancellationToken.Register(() => completion.TrySetCanceled(cancellationToken));
    //         var finished = await Task.WhenAny(completion.Task, Task.Delay(captureTimeout, cancellationToken)).ConfigureAwait(false);
    //
    //         if (finished != completion.Task)
    //         {
    //             Console.WriteLine("[DownloadFetch] Timed out waiting for download URL.");
    //             throw new TimeoutException("Timed out waiting for the download URL.");
    //         }
    //
    //         var downloadUrl = await completion.Task.ConfigureAwait(false);
    //         if (string.IsNullOrWhiteSpace(downloadUrl))
    //         {
    //             Console.WriteLine("[DownloadFetch] No download URL captured.");
    //             throw new InvalidOperationException("BiDi did not expose a download URL.");
    //         }
    //
    //         Console.WriteLine($"[DownloadFetch] Captured URL: {downloadUrl}");
    //
    //         if (!Uri.TryCreate(downloadUrl, UriKind.Absolute, out var uri) || uri is null)
    //             throw new NotSupportedException($"Unsupported download URL: {downloadUrl}");
    //
    //         if (!uri.Scheme.Equals("http", StringComparison.OrdinalIgnoreCase) &&
    //             !uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase))
    //         {
    //             throw new NotSupportedException($"Unsupported download URL scheme: {uri.Scheme}");
    //         }
    //
    //         Console.WriteLine("[DownloadFetch] Fetching URL (with browser cookies)...");
    //         DownloadHttp(driver, downloadUrl, fullDestination, effectiveTimeout);
    //         Console.WriteLine($"[DownloadFetch] Complete: {fullDestination}");
    //         return fullDestination;
    //     }
    //     finally
    //     {
    //         Console.WriteLine("[DownloadFetch] Restoring download behavior.");
    //         try
    //         {
    //             await bidi.Browser.SetDownloadBehaviorAsync(
    //                 DownloadBehavior.Default,
    //                 new SetDownloadBehaviorOptions(),
    //                 cancellationToken).ConfigureAwait(false);
    //         }
    //         catch
    //         {
    //             // Best-effort restore.
    //         }
    //     }
    // }

    /*
    public static string DownloadViaCdp(IWebDriver driver, IWebElement downloadButton, string destinationPath, TimeSpan timeout)
    {
        if (driver is not ChromeDriver and not EdgeDriver)
            throw new NotSupportedException("CDP download fallback is only supported on Chromium-based browsers (Chrome/Edge).");

        if (downloadButton == null)
            throw new ArgumentNullException(nameof(downloadButton));
        if (string.IsNullOrWhiteSpace(destinationPath))
            throw new ArgumentException("Destination path cannot be empty.", nameof(destinationPath));
        
        // TODO: Find a better way to handle timeout and download progress..
        var effectiveTimeout = timeout > TimeSpan.Zero ? timeout : TimeSpan.FromSeconds(60);
        var tempFolder = Path.Combine(Path.GetTempPath(), "RavelasoDownloads", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempFolder);

        var beforeFiles = new HashSet<string>(Directory.GetFiles(tempFolder), StringComparer.OrdinalIgnoreCase);

        try
        {
            ExecuteCdp(driver, "Page.setDownloadBehavior", new Dictionary<string, object?>
            {
                ["behavior"] = "allowAndName",
                ["downloadPath"] = tempFolder,
                ["eventsEnabled"] = true
            });

            Console.WriteLine("[BiDi Download] Clicking download button.");
            downloadButton.Click();

            var completedFile = WaitForCompletedFile(tempFolder, beforeFiles, effectiveTimeout);
            if (completedFile == null)
            {
                var files = string.Join(", ", Directory.GetFiles(tempFolder).Select(Path.GetFileName));
                throw new TimeoutException(
                    "Download did not complete. " +
                    $"Temp folder: {tempFolder}. Files: {files}");
            }

            var parent = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrWhiteSpace(parent))
                Directory.CreateDirectory(parent);

            if (File.Exists(destinationPath))
                File.Delete(destinationPath);

            File.Move(completedFile, destinationPath);
            return destinationPath;
        }
        finally
        {
            try
            {
                ExecuteCdp(driver, "Page.setDownloadBehavior", new Dictionary<string, object?>
                {
                    ["behavior"] = "default"
                });
            }
            catch
            {
                // Best effort restore.
            }

            try
            {
                if (Directory.Exists(tempFolder))
                    Directory.Delete(tempFolder, true);
            }
            catch
            {
                // Best effort cleanup.
            }
        }
    }

    private static string? WaitForCompletedFile(string tempFolder, HashSet<string> beforeFiles, TimeSpan timeout)
    {
        var stopwatch = Stopwatch.StartNew();
        long lastSize = -1;
        DateTime lastSizeChange = DateTime.UtcNow;

        while (stopwatch.Elapsed < timeout)
        {
            var files = Directory.GetFiles(tempFolder);
            var completedCandidates = files
                .Where(f => !IsTemporaryDownloadFile(f))
                .Where(f => !beforeFiles.Contains(f))
                .ToList();

            // If the folder was empty before the click, all completed files are new.
            if (completedCandidates.Count == 0 && beforeFiles.Count == 0)
            {
                completedCandidates = files
                    .Where(f => !IsTemporaryDownloadFile(f))
                    .ToList();
            }

            if (completedCandidates.Count > 0)
            {
                var selectedFile = completedCandidates
                    .OrderByDescending(f => File.GetLastWriteTimeUtc(f))
                    .First();

                var size = new FileInfo(selectedFile).Length;
                if (size != lastSize)
                {
                    lastSize = size;
                    lastSizeChange = DateTime.UtcNow;
                }
                else if (DateTime.UtcNow - lastSizeChange >= TimeSpan.FromMilliseconds(500))
                {
                    return selectedFile;
                }
            }
            else
            {
                lastSize = -1;
                lastSizeChange = DateTime.UtcNow;
            }

            Thread.Sleep(250);
        }

        return null;
    }

    private static bool IsTemporaryDownloadFile(string path)
    {
        var extension = Path.GetExtension(path);
        return TemporaryExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase);
    }

    private static void ExecuteCdp(IWebDriver driver, string command, Dictionary<string, object?> parameters)
    {
        if (driver is ChromeDriver chrome)
        {
            chrome.ExecuteCdpCommand(command, parameters);
            return;
        }
        if (driver is EdgeDriver edge)
        {
            edge.ExecuteCdpCommand(command, parameters);
            return;
        }

        throw new NotSupportedException("CDP download fallback is only supported on Chromium-based browsers (Chrome/Edge).");
    }

    */

    internal static async Task<string> DownloadViaBiDiWithWatcherAsync(
        IWebDriver driver,
        IBiDi bidi,
        IWebElement downloadButton,
        string destinationPath,
        CancellationToken cancellationToken = default,
        TimeSpan? fileWatcherTimeout = null,
        bool overwrite = false)
    {
        if (driver is not (ChromeDriver or EdgeDriver))
            throw new NotSupportedException("BiDi downloads require Chrome or Edge.");

        if (downloadButton == null)
            throw new ArgumentNullException(nameof(downloadButton));
        if (string.IsNullOrWhiteSpace(destinationPath))
            throw new ArgumentException("Destination path cannot be empty.", nameof(destinationPath));

        var fullDestination = Path.GetFullPath(destinationPath);
        var targetDir = Path.GetDirectoryName(fullDestination);
        if (string.IsNullOrWhiteSpace(targetDir))
            targetDir = Environment.CurrentDirectory;
        Directory.CreateDirectory(targetDir);

        if (overwrite && File.Exists(fullDestination))
        {
            RavelasoLog.Info($"[DownloadFile] Overwrite enabled, deleting existing file: {fullDestination}");
            File.Delete(fullDestination);
        }

        var effectiveTimeout = fileWatcherTimeout ?? TimeSpan.FromMinutes(10);
        if (effectiveTimeout <= TimeSpan.Zero)
            effectiveTimeout = TimeSpan.FromMinutes(10);

        var beforeFiles = new HashSet<string>(Directory.GetFiles(targetDir), StringComparer.OrdinalIgnoreCase);

        await bidi.Browser.SetDownloadBehaviorAsync(
            new DownloadBehaviorAllowed(targetDir),
            new SetDownloadBehaviorOptions(),
            cancellationToken).ConfigureAwait(false);

        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        string? suggestedFileName = null;
        string? downloadUrl = null;

        await using var subWillBegin = await bidi.BrowsingContext.DownloadWillBegin.SubscribeAsync(e =>
        {
            downloadUrl = e.Url;

            if (!string.IsNullOrWhiteSpace(e.SuggestedFilename))
            {
                var suggestedPath = Path.Combine(targetDir, e.SuggestedFilename);
                if (beforeFiles.Contains(suggestedPath))
                {
                    completion.TrySetException(new IOException(
                        $"A file named '{e.SuggestedFilename}' already exists in '{targetDir}'. " +
                        "Set overwrite to true or remove the file."));
                    return;
                }

                suggestedFileName = e.SuggestedFilename;
            }

            RavelasoLog.Info($"[DownloadFile] DownloadWillBegin: file={e.SuggestedFilename}, url={e.Url}");
        }, cancellationToken).ConfigureAwait(false);

        await using var subEnd = await bidi.BrowsingContext.DownloadEnd.SubscribeAsync(e =>
        {
            var complete = e as DownloadCompleteEventArgs;
            var canceled = e as DownloadCanceledEventArgs;
            if (complete != null && !string.IsNullOrWhiteSpace(complete.Filepath))
            {
                RavelasoLog.Info($"[DownloadFile] DownloadEnd (event): {complete.Filepath}");
                completion.TrySetResult(complete.Filepath);
            }
            else if (canceled != null)
            {
                var message =
                    $"Download was canceled. File: '{suggestedFileName ?? "unknown"}', URL: '{downloadUrl ?? "unknown"}'.";
                RavelasoLog.Error($"[DownloadFile] {message}");
                completion.TrySetException(new IOException(message));
            }
        }, cancellationToken).ConfigureAwait(false);

        try
        {
            RavelasoLog.Info("[DownloadFile] Clicking download button.");
            downloadButton.Click();

            var sw = DateTime.UtcNow;
            string? completedFile = null;

            while (DateTime.UtcNow - sw < effectiveTimeout && !cancellationToken.IsCancellationRequested)
            {
                if (completion.Task.IsFaulted)
                    completion.Task.GetAwaiter().GetResult();

                if (completion.Task.IsCompletedSuccessfully && File.Exists(completion.Task.Result))
                {
                    completedFile = completion.Task.Result;
                    RavelasoLog.Info($"[DownloadFile] Completed via event: {completedFile}");
                    break;
                }

                var candidate = FindCandidateFile(targetDir, suggestedFileName, beforeFiles);
                if (candidate != null)
                {
                    RavelasoLog.Debug($"[DownloadFile] File found: {candidate}. Waiting up to {EventGracePeriod.TotalSeconds}s for the completion event.");

                    await Task.WhenAny(completion.Task, Task.Delay(EventGracePeriod, cancellationToken)).ConfigureAwait(false);

                    if (completion.Task.IsFaulted)
                        completion.Task.GetAwaiter().GetResult();

                    if (completion.Task.IsCompletedSuccessfully && File.Exists(completion.Task.Result))
                    {
                        completedFile = completion.Task.Result;
                        RavelasoLog.Info($"[DownloadFile] Completed via event: {completedFile}");
                    }
                    else
                    {
                        completedFile = candidate;
                        RavelasoLog.Info($"[DownloadFile] Completed via file watcher: {completedFile}");
                    }
                    break;
                }

                await Task.WhenAny(completion.Task, Task.Delay(WatcherPollInterval, cancellationToken)).ConfigureAwait(false);
            }

            if (cancellationToken.IsCancellationRequested)
                throw new OperationCanceledException(cancellationToken);

            if (string.IsNullOrWhiteSpace(completedFile) || !File.Exists(completedFile))
            {
                var message =
                    $"Download did not complete within {effectiveTimeout}. " +
                    $"File: '{suggestedFileName ?? "unknown"}', URL: '{downloadUrl ?? "unknown"}'. " +
                    $"Target folder: {targetDir}.{Environment.NewLine}{DescribeFolder(targetDir)}";
                RavelasoLog.Error($"[DownloadFile] {message}");
                throw new TimeoutException(message);
            }

            if (!string.Equals(completedFile, fullDestination, StringComparison.OrdinalIgnoreCase))
            {
                if (File.Exists(fullDestination))
                    File.Delete(fullDestination);
                File.Move(completedFile, fullDestination, overwrite: true);
            }

            RavelasoLog.Info($"[DownloadFile] Complete: {fullDestination}");
            return fullDestination;
        }
        finally
        {
            try
            {
                await bidi.Browser.SetDownloadBehaviorAsync(
                    DownloadBehavior.Default,
                    new SetDownloadBehaviorOptions(),
                    cancellationToken).ConfigureAwait(false);
            }
            catch
            {
                // Best-effort restore.
            }
        }
    }

    private static string? FindCandidateFile(string targetDir, string? suggestedFileName, HashSet<string> beforeFiles)
    {
        if (!string.IsNullOrWhiteSpace(suggestedFileName))
        {
            var suggestedPath = Path.Combine(targetDir, suggestedFileName);
            if (File.Exists(suggestedPath))
                return suggestedPath;
        }

        return Directory.GetFiles(targetDir)
            .Where(f => !beforeFiles.Contains(f, StringComparer.OrdinalIgnoreCase))
            .Where(f => !new[] { ".crdownload", ".tmp", ".part", ".download" }.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase))
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .FirstOrDefault();
    }

    private static string DescribeFolder(string folder)
    {
        try
        {
            var lines = Directory.GetFiles(folder)
                .Select(f => new FileInfo(f))
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .Take(20)
                .Select(f => $"  {f.Name} ({f.Length} bytes, {f.LastWriteTime:HH:mm:ss})")
                .ToList();

            return lines.Count == 0
                ? "Folder is empty."
                : "Folder contents:" + Environment.NewLine + string.Join(Environment.NewLine, lines);
        }
        catch (Exception ex)
        {
            return $"Folder listing failed: {ex.Message}";
        }
    }

    private static void CopyCookies(IWebDriver driver, CookieContainer container)
    {
        try
        {
            var uri = new Uri(driver.Url);
            var host = uri.Host;

            foreach (var cookie in driver.Manage().Cookies.AllCookies)
            {
                var domain = string.IsNullOrWhiteSpace(cookie.Domain) ? host : cookie.Domain.TrimStart('.');
                var path = string.IsNullOrWhiteSpace(cookie.Path) ? "/" : cookie.Path;

                try
                {
                    container.Add(new System.Net.Cookie(cookie.Name, cookie.Value, path, domain));
                }
                catch
                {
                    try
                    {
                        container.Add(uri, new System.Net.Cookie(cookie.Name, cookie.Value, path, domain));
                    }
                    catch
                    {
                        // Ignore cookies that cannot be transferred.
                    }
                }
            }
        }
        catch
        {
            // Ignore cookie extraction failures.
        }
    }

    private static string GetUserAgent(IWebDriver driver)
    {
        try
        {
            return ((IJavaScriptExecutor)driver).ExecuteScript("return navigator.userAgent;")?.ToString() ?? string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }
}
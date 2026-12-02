using System.Net;
using System.Text.RegularExpressions;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Edge;
using OpenQA.Selenium.Firefox;
using OpenQA.Selenium.BiDi;
using OpenQA.Selenium.BiDi.Browser;
using OpenQA.Selenium.BiDi.BrowsingContext;

// ReSharper disable CheckNamespace
namespace Ravelaso.UiPath.Selenium.Core;

internal static class DownloadHelper
{
    private static readonly string[] TemporaryExtensions = { ".crdownload", ".tmp", ".part", ".download" };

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

    internal static async Task<string> DownloadViaBiDiAsync(
        IWebDriver driver,
        IWebElement downloadButton,
        string destinationPath,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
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

        var beforeFiles = new HashSet<string>(
            Directory.GetFiles(targetDir),
            StringComparer.OrdinalIgnoreCase);

        var effectiveTimeout = timeout > TimeSpan.Zero ? timeout : TimeSpan.FromSeconds(60);

        
        IBiDi bidi;
        try
        {
            bidi = await driver.AsBiDiAsync(_ => { }, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Unable to create a WebDriver BiDi session for downloads.", ex);
        }

        try
        {
            await bidi.Browser.SetDownloadBehaviorAsync(
                new DownloadBehaviorAllowed(targetDir),
                new SetDownloadBehaviorOptions(),
                cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Unable to configure BiDi download behavior.", ex);
        }

        
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        string? expectedDownloadId = null;
        string? expectedFileName = null;

        await using var beginSubscription =
            await bidi.BrowsingContext.DownloadWillBegin.SubscribeAsync(e =>
            {
                expectedDownloadId = e.Download.Id;
                expectedFileName = e.SuggestedFilename;

                            }, cancellationToken).ConfigureAwait(false);

        await using var endSubscription =
            await bidi.BrowsingContext.DownloadEnd.SubscribeAsync(e =>
            {
                var complete = e as DownloadCompleteEventArgs;
                var canceled = e as DownloadCanceledEventArgs;

                var downloadId = complete?.Download.Id ?? canceled?.Download.Id;
                if (expectedDownloadId is not null &&
                    downloadId is not null &&
                    downloadId != expectedDownloadId)
                {
                    return;
                }

                
                if (complete != null)
                {
                    completion.TrySetResult(complete.Filepath ?? string.Empty);
                }
                else if (canceled != null)
                {
                    completion.TrySetException(
                        new OperationCanceledException("Download was canceled."));
                }
            }, cancellationToken).ConfigureAwait(false);

                downloadButton.Click();

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(effectiveTimeout);

        using var timeoutRegistration = timeoutCts.Token.Register(() =>
            completion.TrySetException(
                new TimeoutException(
                    $"Download did not complete within {effectiveTimeout.TotalSeconds}s.")));

        var downloadedPath = await completion.Task.ConfigureAwait(false);

        
        if (string.IsNullOrWhiteSpace(downloadedPath) || !File.Exists(downloadedPath))
        {
            if (!string.IsNullOrWhiteSpace(expectedFileName))
            {
                var suggestedPath = Path.Combine(
                    targetDir,
                    Path.GetFileName(expectedFileName));

                if (File.Exists(suggestedPath))
                {
                    downloadedPath = suggestedPath;
                                    }
            }

            if (string.IsNullOrWhiteSpace(downloadedPath) || !File.Exists(downloadedPath))
            {
                downloadedPath = Directory.GetFiles(targetDir)
                    .Where(f => !beforeFiles.Contains(f))
                    .OrderByDescending(File.GetLastWriteTimeUtc)
                    .FirstOrDefault();
            }

            if (string.IsNullOrWhiteSpace(downloadedPath) || !File.Exists(downloadedPath))
            {
                downloadedPath = Directory.GetFiles(targetDir)
                    .OrderByDescending(File.GetLastWriteTimeUtc)
                    .FirstOrDefault();
            }

            if (string.IsNullOrWhiteSpace(downloadedPath) || !File.Exists(downloadedPath))
            {
                throw new TimeoutException(
                    $"Download did not complete within {effectiveTimeout.TotalSeconds}s. " +
                    $"Target folder: {targetDir}.");
            }

                    }

        if (!string.Equals(downloadedPath, fullDestination, StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                if (File.Exists(fullDestination))
                    File.Delete(fullDestination);
            }
            catch (IOException)
            {
                // Destination may be locked; let File.Move report the final error.
            }

            File.Move(downloadedPath, fullDestination, overwrite: true);
        }

                return fullDestination;
    }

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
                    $"Download did not complete within {effectiveTimeout.TotalSeconds}s. " +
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
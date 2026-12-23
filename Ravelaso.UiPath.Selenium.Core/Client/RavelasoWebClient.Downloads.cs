
// ReSharper disable CheckNamespace
namespace Ravelaso.UiPath.Selenium.Core;

public partial class RavelasoWebClient
{
    /// <summary>
    /// Downloads a file triggered by the specified element using BiDi (allowed behavior + file watcher).
    /// </summary>
    /// <param name="downloadButton">Locator of the element that triggers the download.</param>
    /// <param name="destinationPath">Final path where the downloaded file is saved.</param>
    /// <param name="beforeStepDelay">Delay applied before the step starts.</param>
    /// <param name="fileWatcherTimeout">Maximum time to wait for the downloaded file. If null, defaults to 10 minutes.</param>
    /// <param name="overwrite">If true, deletes an existing destination file before clicking. If false, fails when a file with the suggested name already exists.</param>
    public string DownloadFile(Locator downloadButton, string destinationPath, TimeSpan? beforeStepDelay = null, TimeSpan? fileWatcherTimeout = null, bool overwrite = false)
    {
        return DownloadFileAsync(downloadButton, destinationPath, beforeStepDelay, fileWatcherTimeout, overwrite: overwrite).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Downloads a file triggered by the specified element using BiDi (allowed behavior + file watcher).
    /// </summary>
    /// <param name="downloadButton">Locator of the element that triggers the download.</param>
    /// <param name="destinationPath">Final path where the downloaded file is saved.</param>
    /// <param name="beforeStepDelay">Delay applied before the step starts.</param>
    /// <param name="fileWatcherTimeout">Maximum time to wait for the downloaded file. If null, defaults to 10 minutes.</param>
    /// <param name="cancellationToken">Token to cancel the download.</param>
    /// <param name="overwrite">If true, deletes an existing destination file before clicking. If false, fails when a file with the suggested name already exists.</param>
    public async Task<string> DownloadFileAsync(Locator downloadButton, string destinationPath, TimeSpan? beforeStepDelay = null, TimeSpan? fileWatcherTimeout = null, CancellationToken cancellationToken = default, bool overwrite = false)
    {
        BeforeStep(beforeStepDelay);

        if (downloadButton == null)
            throw new ArgumentNullException(nameof(downloadButton));
        if (string.IsNullOrWhiteSpace(destinationPath))
            throw new ArgumentException("Destination path cannot be empty.", nameof(destinationPath));

        var fullPath = Path.GetFullPath(destinationPath);
        var parent = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrWhiteSpace(parent))
            Directory.CreateDirectory(parent);

        RavelasoLog.Info($"DownloadFile: {downloadButton.ToBy()} -> {fullPath}");
        var element = WaitElement(downloadButton.ToBy());

        if (!Options.UseBiDi)
            throw new NotSupportedException("Button-triggered downloads require UseBiDi = true.");

        var bidi = await GetBiDiAsync(cancellationToken);
        return await DownloadHelper.DownloadViaBiDiWithWatcherAsync(_driver, bidi, element, fullPath, cancellationToken, fileWatcherTimeout, overwrite);
    }

    /*
    // Previous download variants (kept for reference):
    // - DownloadFileBidi / DownloadFileBidiAsync  (BiDi file flow, event-based)
    // - DownloadFileFetch / DownloadFileFetchAsync (capture URL + HTTP fetch)
    // - DownloadFromUrl
    // - TryGetDownloadUrl
    */

    // public string DebugDownload(Locator downloadButton, string destinationPath, TimeSpan? beforeStepDelay = null, TimeSpan? timeout = null)
    // {
    //     return DebugDownloadAsync(downloadButton, destinationPath, beforeStepDelay, timeout).GetAwaiter().GetResult();
    // }
    //
    // public async Task<string> DebugDownloadAsync(Locator downloadButton, string destinationPath, TimeSpan? beforeStepDelay = null, TimeSpan? timeout = null, CancellationToken cancellationToken = default)
    // {
    //     BeforeStep(beforeStepDelay);
    //
    //     if (downloadButton == null)
    //         throw new ArgumentNullException(nameof(downloadButton));
    //     if (string.IsNullOrWhiteSpace(destinationPath))
    //         throw new ArgumentException("Destination path cannot be empty.", nameof(destinationPath));
    //
    //     var effectiveTimeout =
    //         timeout ?? (ElementWaitTimeout > TimeSpan.Zero ? ElementWaitTimeout : TimeSpan.FromHours(1));
    //     var fullPath = Path.GetFullPath(destinationPath);
    //     var parent = Path.GetDirectoryName(fullPath);
    //     if (!string.IsNullOrWhiteSpace(parent))
    //         Directory.CreateDirectory(parent);
    //
    //     var element = WaitElement(downloadButton.ToBy(), effectiveTimeout);
    //
    //     if (!Options.UseBiDi)
    //         throw new NotSupportedException("UseBiDi must be enabled for DebugDownload.");
    //
    //     var bidi = await GetBiDiAsync(cancellationToken);
    //
    //     var targetDir = Path.GetDirectoryName(fullPath);
    //     if (string.IsNullOrWhiteSpace(targetDir))
    //         targetDir = Environment.CurrentDirectory;
    //     Directory.CreateDirectory(targetDir);
    //
    //     var beforeFiles = new HashSet<string>(Directory.GetFiles(targetDir), StringComparer.OrdinalIgnoreCase);
    //
    //     await bidi.Browser.SetDownloadBehaviorAsync(
    //         new DownloadBehaviorAllowed(targetDir),
    //         new SetDownloadBehaviorOptions(),
    //         cancellationToken).ConfigureAwait(false);
    //
    //     await using var subDownloadWillBegin = await bidi.BrowsingContext.DownloadWillBegin.SubscribeAsync(e =>
    //     {
    //         Console.WriteLine($"[DebugDownload] DownloadWillBegin: id={e.Download.Id}, file={e.SuggestedFilename}, url={e.Url}, t={DateTime.UtcNow:O}");
    //     }, cancellationToken).ConfigureAwait(false);
    //
    //     await using var subDownloadEnd = await bidi.BrowsingContext.DownloadEnd.SubscribeAsync(e =>
    //     {
    //         var complete = e as DownloadCompleteEventArgs;
    //         var canceled = e as DownloadCanceledEventArgs;
    //         Console.WriteLine($"[DebugDownload] DownloadEnd: id={complete?.Download.Id ?? canceled?.Download.Id}, status={(complete != null ? "completed" : "canceled")}, path={complete?.Filepath}, t={DateTime.UtcNow:O}");
    //     }, cancellationToken).ConfigureAwait(false);
    //
    //     await using var subBeforeRequest = await bidi.Network.BeforeRequestSent.SubscribeAsync(e =>
    //     {
    //         Console.WriteLine($"[DebugDownload] BeforeRequestSent: {e.Request.Method} {e.Request.Url}, t={DateTime.UtcNow:O}");
    //     }, cancellationToken).ConfigureAwait(false);
    //
    //     await using var subResponseStarted = await bidi.Network.ResponseStarted.SubscribeAsync(e =>
    //     {
    //         Console.WriteLine($"[DebugDownload] ResponseStarted: {e.Response.Status} {e.Response.Url}, t={DateTime.UtcNow:O}");
    //     }, cancellationToken).ConfigureAwait(false);
    //
    //     await using var subResponseCompleted = await bidi.Network.ResponseCompleted.SubscribeAsync(e =>
    //     {
    //         Console.WriteLine($"[DebugDownload] ResponseCompleted: {e.Response.Status} {e.Response.Url}, t={DateTime.UtcNow:O}");
    //     }, cancellationToken).ConfigureAwait(false);
    //
    //     await using var subFetchError = await bidi.Network.FetchError.SubscribeAsync(e =>
    //     {
    //         Console.WriteLine($"[DebugDownload] FetchError: {e.ErrorText} {e.Request.Url}, t={DateTime.UtcNow:O}");
    //     }, cancellationToken).ConfigureAwait(false);
    //
    //     await using var subLog = await bidi.Log.EntryAdded.SubscribeAsync(e =>
    //     {
    //         Console.WriteLine($"[DebugDownload] Log: [{e.Level}] {e.Text}, t={DateTime.UtcNow:O}");
    //     }, cancellationToken).ConfigureAwait(false);
    //
    //     try
    //     {
    //         Console.WriteLine("[DebugDownload] Clicking download button.");
    //         element.Click();
    //
    //         var sw = DateTime.UtcNow;
    //         string? completedFile = null;
    //         while (DateTime.UtcNow - sw < effectiveTimeout)
    //         {
    //             var candidates = Directory.GetFiles(targetDir)
    //                 .Where(f => !new[] { ".crdownload", ".tmp", ".part", ".download" }.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase))
    //                 .OrderByDescending(File.GetLastWriteTimeUtc)
    //                 .FirstOrDefault();
    //
    //             if (!string.IsNullOrWhiteSpace(candidates) && File.Exists(candidates))
    //             {
    //                 completedFile = candidates;
    //                 break;
    //             }
    //
    //             await Task.Delay(250, cancellationToken).ConfigureAwait(false);
    //         }
    //
    //         if (string.IsNullOrWhiteSpace(completedFile) || !File.Exists(completedFile))
    //             throw new TimeoutException($"Download did not complete. Target folder: {targetDir}.");
    //
    //         if (!string.Equals(completedFile, fullPath, StringComparison.OrdinalIgnoreCase))
    //         {
    //             if (File.Exists(fullPath))
    //                 File.Delete(fullPath);
    //             File.Move(completedFile, fullPath, overwrite: true);
    //         }
    //
    //         Console.WriteLine($"[DebugDownload] Complete: {fullPath}");
    //         return fullPath;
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
    //             // Best-effort restore.
    //         }
    //     }
    // }
}

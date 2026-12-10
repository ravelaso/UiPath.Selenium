// ReSharper disable CheckNamespace
using System.Threading;
using System.Threading.Tasks;

namespace Ravelaso.UiPath.Selenium.Core;

public partial class RavelasoWebClient
{
    /// <summary>
    /// Downloads a file triggered by the specified element.
    /// Uses the BiDi download flow, listening to events.
    /// </summary>
    public string DownloadFileBiDi(Locator downloadButton, string destinationPath, TimeSpan? beforeStepDelay = null, TimeSpan? timeout = null)
    {
        return DownloadFileAsync(downloadButton, destinationPath, beforeStepDelay, timeout).GetAwaiter().GetResult();
    }
    private async Task<string> DownloadFileAsync(Locator downloadButton, string destinationPath, TimeSpan? beforeStepDelay = null, TimeSpan? timeout = null, CancellationToken cancellationToken = default)
    {
        BeforeStep(beforeStepDelay);

        if (downloadButton == null)
            throw new ArgumentNullException(nameof(downloadButton));
        if (string.IsNullOrWhiteSpace(destinationPath))
            throw new ArgumentException("Destination path cannot be empty.", nameof(destinationPath));

        var effectiveTimeout =
            timeout ?? (ElementWaitTimeout > TimeSpan.Zero ? ElementWaitTimeout : TimeSpan.FromSeconds(60));
        var fullPath = Path.GetFullPath(destinationPath);
        var parent = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrWhiteSpace(parent))
            Directory.CreateDirectory(parent);

        var element = WaitElement(downloadButton.ToBy(), effectiveTimeout);
        
        // var url = DownloadHelper.TryGetDownloadUrl(_driver, element);
        //
        //
        // if (!string.IsNullOrWhiteSpace(url))
        // {
        //     DownloadHelper.DownloadHttp(_driver, url, fullPath, effectiveTimeout);
        //     return fullPath;
        // }

        if (!Options.UseBiDi)
            throw new NotSupportedException("Button-triggered downloads require UseBiDi = true.");

        var bidi = await GetBiDiAsync(cancellationToken);
        return await DownloadHelper.DownloadViaBiDiAsync(_driver, bidi, element, fullPath, cancellationToken);
    }

    /// <summary>
    /// Downloads a file by capturing its URL (via BiDi when needed) and fetching it over HTTP.
    /// </summary>
    public string DownloadFile(Locator downloadButton, string destinationPath, TimeSpan? beforeStepDelay = null, TimeSpan? timeout = null)
    {
        return DownloadFileFetchAsync(downloadButton, destinationPath, beforeStepDelay, timeout).GetAwaiter().GetResult();
    }

    private async Task<string> DownloadFileFetchAsync(Locator downloadButton, string destinationPath, TimeSpan? beforeStepDelay = null, TimeSpan? timeout = null, CancellationToken cancellationToken = default)
    {
        BeforeStep(beforeStepDelay);

        if (downloadButton == null)
            throw new ArgumentNullException(nameof(downloadButton));
        if (string.IsNullOrWhiteSpace(destinationPath))
            throw new ArgumentException("Destination path cannot be empty.", nameof(destinationPath));

        var effectiveTimeout =
            timeout ?? (ElementWaitTimeout > TimeSpan.Zero ? ElementWaitTimeout : TimeSpan.FromSeconds(60));
        var fullPath = Path.GetFullPath(destinationPath);
        var parent = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrWhiteSpace(parent))
            Directory.CreateDirectory(parent);

        var element = WaitElement(downloadButton.ToBy(), effectiveTimeout);

        if (!Options.UseBiDi)
            throw new NotSupportedException("UseBiDi must be enabled to capture the download URL.");

        var bidi = await GetBiDiAsync(cancellationToken);
        return await DownloadHelper.DownloadFileFetchAsync(_driver, bidi, element, fullPath, cancellationToken, effectiveTimeout);
    }

    /// <summary>
    /// Downloads a file from a direct URL using the browser cookies/session.
    /// </summary>
    public string DownloadFromUrl(string url, string destinationPath, TimeSpan? beforeStepDelay = null, TimeSpan? timeout = null)
    {
        BeforeStep(beforeStepDelay);

        if (string.IsNullOrWhiteSpace(url))
            throw new ArgumentException("URL cannot be empty.", nameof(url));
        if (string.IsNullOrWhiteSpace(destinationPath))
            throw new ArgumentException("Destination path cannot be empty.", nameof(destinationPath));

        var effectiveTimeout =
            timeout ?? (ElementWaitTimeout > TimeSpan.Zero ? ElementWaitTimeout : TimeSpan.FromSeconds(60));
        var fullPath = Path.GetFullPath(destinationPath);
        var parent = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrWhiteSpace(parent))
            Directory.CreateDirectory(parent);

        DownloadHelper.DownloadHttp(_driver, url, fullPath, effectiveTimeout);
        return fullPath;
    }

    /// <summary>
    /// Tries to extract a download URL from an element without triggering the download.
    /// </summary>
    public string? TryGetDownloadUrl(Locator downloadButton)
    {
        BeforeStep();

        if (downloadButton == null)
            throw new ArgumentNullException(nameof(downloadButton));

        var element = WaitElement(downloadButton.ToBy(), ElementWaitTimeout);
        return DownloadHelper.TryGetDownloadUrl(_driver, element);
    }

}






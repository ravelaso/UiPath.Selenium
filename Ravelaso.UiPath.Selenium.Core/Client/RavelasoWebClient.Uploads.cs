using OpenQA.Selenium;
using OpenQA.Selenium.BiDi;
using OpenQA.Selenium.BiDi.BrowsingContext;
using OpenQA.Selenium.BiDi.Input;
using OpenQA.Selenium.BiDi.Script;
using System.Collections.Immutable;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

// ReSharper disable CheckNamespace
namespace Ravelaso.UiPath.Selenium.Core;

public partial class RavelasoWebClient
{
    /// <summary>
    /// Uploads a file using a locator. Tries BiDi first, then falls back to classic Selenium.
    /// </summary>
    public void UploadFile(
        By locator,
        string filePath,
        bool makeVisible = true,
        TimeSpan? beforeStepDelay = null,
        TimeSpan? timeout = null)
    {
        UploadFileAsync(locator, filePath, makeVisible, beforeStepDelay, timeout, CancellationToken.None)
            .GetAwaiter().GetResult();
    }

    /// <summary>
    /// Uploads a file using a locator. Tries BiDi first, then falls back to classic Selenium.
    /// </summary>
    public async Task UploadFileAsync(
        By locator,
        string filePath,
        bool makeVisible = true,
        TimeSpan? beforeStepDelay = null,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        BeforeStep(beforeStepDelay);

        if (locator == null)
            throw new ArgumentNullException(nameof(locator));
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("File path cannot be empty.", nameof(filePath));

        var fullPath = Path.GetFullPath(filePath);
        if (!File.Exists(fullPath))
            throw new FileNotFoundException("Upload file not found.", fullPath);

        var element = WaitElement(locator, timeout);
        var isFileInput = string.Equals(
            element.GetAttribute("type"),
            "file",
            StringComparison.OrdinalIgnoreCase);

        // 1. BiDi file-dialog flow for button-triggered pickers.
        if (!isFileInput && Options.UseBiDi)
            try
            {
                var bidi = await GetBiDiAsync(cancellationToken);
                var context = await GetBrowsingContextAsync(bidi, cancellationToken);

                var completion = new TaskCompletionSource<bool>(
                    TaskCreationOptions.RunContinuationsAsynchronously);

                Exception? dialogError = null;

                await using var subscription =
                    await bidi.Input.FileDialogOpened.SubscribeAsync(async e =>
                    {
                        try
                        {
                            if (!e.Multiple && new[] { fullPath }.Length > 1)
                            {
                                completion.TrySetException(
                                    new InvalidOperationException("This input accepts only one file."));
                                return;
                            }

                            if (e.Element is null)
                                throw new InvalidOperationException(
                                    "The file dialog did not provide an element reference.");

                            await e.Context.Input.SetFilesAsync(
                                e.Element,
                                ImmutableArray.Create(fullPath),
                                new(),
                                cancellationToken);
                            completion.TrySetResult(true);
                        }
                        catch (Exception ex)
                        {
                            dialogError = ex;
                            completion.TrySetException(ex);
                        }
                    }, cancellationToken);

                element.Click();

                var dialogTask = completion.Task;
                var timeoutTask = Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
                if (await Task.WhenAny(dialogTask, timeoutTask) == dialogTask)
                {
                    await dialogTask;
                    return;
                }
            }
            catch
            {
                // Fall through to the next strategy.
            }

        // 2. BiDi input.setFiles for an already-located file input.
        if (isFileInput && Options.UseBiDi)
            try
            {
                var bidi = await GetBiDiAsync(cancellationToken);
                var context = await GetBrowsingContextAsync(bidi, cancellationToken);
                var bidiLocator = ToBiDiLocator(locator);

                if (bidiLocator is not null)
                {
                    var nodes = await context.LocateNodesAsync(
                        bidiLocator,
                        null,
                        cancellationToken);

                    var node = nodes.Nodes.FirstOrDefault();
                    if (node is not null)
                    {
                        var shared = new SharedReference(node.SharedId);

                        await context.Input.SetFilesAsync(
                            shared,
                            ImmutableArray.Create(fullPath),
                            new(),
                            cancellationToken);

                        return;
                    }
                }
            }
            catch
            {
                // Fall through to classic Selenium.
            }

        // 3. Classic Selenium fallback.
        if (isFileInput)
            try
            {
                if (makeVisible)
                    MakeInputVisible(element);

                element.SendKeys(fullPath);

                try
                {
                    ((IJavaScriptExecutor)_driver).ExecuteScript(
                        "arguments[0].dispatchEvent(new Event('change', { bubbles: true }));",
                        element);
                }
                catch
                {
                    // Best effort.
                }

                return;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("File upload failed.", ex);
            }

        throw new InvalidOperationException(
            "File upload failed: no file dialog was opened and the element is not a file input.");
    }

    private async Task<BrowsingContext> GetBrowsingContextAsync(
        IBiDi bidi,
        CancellationToken cancellationToken)
    {
        var tree = await bidi.BrowsingContext.GetTreeAsync(null, cancellationToken);
        return tree.Contexts
                   .FirstOrDefault(c => c.Url == _driver.Url)?.Context
               ?? tree.Contexts.First().Context;
    }

    private static OpenQA.Selenium.BiDi.BrowsingContext.Locator? ToBiDiLocator(By by)
    {
        var text = by.ToString();

        if (text.StartsWith("By.CssSelector:", StringComparison.Ordinal))
            return new CssLocator(text.Substring("By.CssSelector:".Length).Trim());

        if (text.StartsWith("By.XPath:", StringComparison.Ordinal))
            return new XPathLocator(text.Substring("By.XPath:".Length).Trim());

        if (text.StartsWith("By.Id:", StringComparison.Ordinal))
            return new CssLocator("#" + text.Substring("By.Id:".Length).Trim());

        if (text.StartsWith("By.Name:", StringComparison.Ordinal))
            return new CssLocator("[name=\"" + text.Substring("By.Name:".Length).Trim() + "\"]");

        return null;
    }

    private static void MakeInputVisible(IWebElement element)
    {
        ((IJavaScriptExecutor)element).ExecuteScript(
            "arguments[0].style.display='block';" +
            "arguments[0].style.visibility='visible';" +
            "arguments[0].removeAttribute('hidden');",
            element);
    }
}
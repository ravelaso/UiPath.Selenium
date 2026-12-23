using OpenQA.Selenium;
// ReSharper disable MethodOverloadWithOptionalParameter

// ReSharper disable CheckNamespace
namespace Ravelaso.UiPath.Selenium.Core;

public partial class RavelasoWebClient
{
    /// <summary>
    /// Checks if an element exists on the page. Without a timeout, performs an immediate check.
    /// </summary>
    /// <param name="locator">The element locator.</param>
    /// <param name="beforeStepDelay">Optional delay before this operation. If null, uses GlobalDelay.</param>
    /// <param name="timeout">The timeout to wait for the element. If null, performs an immediate check.</param>
    /// <returns>True if the element is found; false otherwise.</returns>
    /// <example>
    /// <code>
    /// // Check if login page is displayed
    /// if (client.Exists(Loc.Id("btnLogin")))
    ///     Console.WriteLine("Login page");
    /// </code>
    /// </example>
    public bool Exists(Locator locator, TimeSpan? beforeStepDelay = null, TimeSpan? timeout = null)
    {
        return Exists(locator.ToBy(), beforeStepDelay, timeout);
    }

    /// <summary>
    /// Checks if an element is displayed on the page.
    /// </summary>
    /// <param name="locator">The element locator.</param>
    /// <param name="beforeStepDelay">Optional delay before this operation. If null, uses GlobalDelay.</param>
    /// <param name="timeout">Optional timeout override for this operation. If null, performs an immediate check.</param>
    public bool IsDisplayed(Locator locator, TimeSpan? beforeStepDelay = null, TimeSpan? timeout = null)
    {
        return IsDisplayed(locator.ToBy(), beforeStepDelay, timeout);
    }

    /// <summary>
    /// Waits for an element to appear on the page.
    /// </summary>
    /// <param name="locator">The element locator.</param>
    /// <param name="beforeStepDelay">Optional delay before this operation. If null, uses GlobalDelay.</param>
    /// <param name="timeout">The timeout to wait for the element. If null, uses <see cref="ElementWaitTimeout"/>.</param>
    /// <returns>True if the element appears within the timeout; false otherwise.</returns>
    public bool WaitFor(Locator locator, TimeSpan? beforeStepDelay = null, TimeSpan? timeout = null)
    {
        return WaitFor(locator.ToBy(), beforeStepDelay, timeout);
    }

    internal bool Exists(By locator, TimeSpan? beforeStepDelay = null, TimeSpan? timeout = null)
    {
        BeforeStep(beforeStepDelay);
        try
        {
            WaitElement(locator, timeout ?? TimeSpan.Zero);
            return true;
        }
        catch (WebDriverTimeoutException)
        {
            return false;
        }
        catch (NotFoundException)
        {
            return false;
        }
    }

    internal bool IsDisplayed(By locator, TimeSpan? beforeStepDelay = null, TimeSpan? timeout = null)
    {
        BeforeStep(beforeStepDelay);
        try
        {
            var element = WaitElement(locator, timeout ?? TimeSpan.Zero);
            return element.Displayed;
        }
        catch (NotFoundException)
        {
            return false;
        }
        catch (WebDriverTimeoutException)
        {
            return false;
        }
    }

    internal bool WaitFor(By locator, TimeSpan? beforeStepDelay = null, TimeSpan? timeout = null)
    {
        BeforeStep(beforeStepDelay);
        try
        {
            WaitElement(locator, timeout);
            return true;
        }
        catch (WebDriverTimeoutException)
        {
            return false;
        }
        catch (NotFoundException)
        {
            return false;
        }
    }

    /// <summary>
    /// Waits for an anchored element to appear, without requiring the caller to call
    /// <see cref="AnchorLocator.Resolve()"/>. Returns true as soon as the anchor resolves.
    /// </summary>
    /// <param name="anchor">The anchor locator to resolve.</param>
    /// <param name="beforeStepDelay">Optional delay before this operation. If null, uses GlobalDelay.</param>
    /// <param name="timeout">Maximum time to wait. If null, uses <see cref="ElementWaitTimeout"/>.</param>
    /// <returns>True if the anchored element appears within the timeout; false otherwise.</returns>
    public bool WaitFor(AnchorLocator anchor, TimeSpan? beforeStepDelay = null, TimeSpan? timeout = null)
    {
        BeforeStep(beforeStepDelay);

        if (anchor == null)
            throw new ArgumentNullException(nameof(anchor));

        var effectiveTimeout =
            timeout ?? (ElementWaitTimeout > TimeSpan.Zero ? ElementWaitTimeout : TimeSpan.FromSeconds(60));
        try
        {
            anchor.WithTimeout(effectiveTimeout).Resolve(this);
            return true;
        }
        catch (NoSuchElementException)
        {
            return false;
        }
        catch (WebDriverTimeoutException)
        {
            return false;
        }
        catch (NotFoundException)
        {
            return false;
        }
    }

    /// <summary>
    /// Checks whether an anchored element appears within the specified timeout,
    /// without requiring the caller to call <see cref="AnchorLocator.Resolve()"/>.
    /// </summary>
    /// <param name="anchor">The anchor locator to resolve.</param>
    /// <param name="beforeStepDelay">Optional delay before this operation. If null, uses GlobalDelay.</param>
    /// <param name="timeout">Maximum time to wait. If null, performs an immediate check.</param>
    /// <returns>True if the anchored element appears within the timeout; false otherwise.</returns>
    public bool Exists(AnchorLocator anchor, TimeSpan? beforeStepDelay = null, TimeSpan? timeout = null)
    {
        BeforeStep(beforeStepDelay);

        if (anchor == null)
            throw new ArgumentNullException(nameof(anchor));

        var effectiveTimeout = timeout.HasValue && timeout.Value > TimeSpan.Zero
            ? timeout.Value
            : TimeSpan.FromMilliseconds(1);

        try
        {
            anchor.WithTimeout(effectiveTimeout).Resolve(this);
            return true;
        }
        catch (NoSuchElementException)
        {
            return false;
        }
        catch (WebDriverTimeoutException)
        {
            return false;
        }
        catch (NotFoundException)
        {
            return false;
        }
    }
}

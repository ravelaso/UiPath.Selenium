namespace Ravelaso.UiPath.Selenium.Core;

/// <summary>
/// Minimum level written by a log source. Lines at or above this detail level are kept; more detailed lines are dropped.
/// </summary>
public enum RavelasoLogLevel
{
    /// <summary>No log lines.</summary>
    None,

    /// <summary>Errors only.</summary>
    Error,

    /// <summary>Warnings and errors.</summary>
    Warn,

    /// <summary>General information.</summary>
    Info,

    /// <summary>Debugging details: command names, element lookups, and results.</summary>
    Debug,

    /// <summary>The most detailed output, including large command payloads.</summary>
    Trace
}

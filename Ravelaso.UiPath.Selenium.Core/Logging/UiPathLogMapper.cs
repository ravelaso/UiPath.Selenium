using UiPath.CodedWorkflows;

namespace Ravelaso.UiPath.Selenium.Core;

/// <summary>
/// Maps library log levels to the levels of the UiPath coded workflow logger.
/// </summary>
internal static class UiPathLogMapper
{
    /// <summary>
    /// Longest message sent to the UiPath logger. Longer messages are truncated.
    /// </summary>
    internal const int MaxMessageLength = 10000;

    internal static LogLevel? Map(RavelasoLogLevel level) => level switch
    {
        RavelasoLogLevel.Trace or RavelasoLogLevel.Debug => LogLevel.Trace,
        RavelasoLogLevel.Info => LogLevel.Info,
        RavelasoLogLevel.Warn => LogLevel.Warn,
        RavelasoLogLevel.Error => LogLevel.Error,
        _ => null
    };

    internal static string Truncate(string message) =>
        message.Length <= MaxMessageLength ? message : message[..MaxMessageLength];
}

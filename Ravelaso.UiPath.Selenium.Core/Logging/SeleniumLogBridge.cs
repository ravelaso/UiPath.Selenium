using OpenQA.Selenium.Internal.Logging;

namespace Ravelaso.UiPath.Selenium.Core;

/// <summary>
/// Routes Selenium's internal logs to the <see cref="RavelasoLog"/> file. Selenium output never goes to the console.
/// </summary>
internal static class SeleniumLogBridge
{
    private static readonly object Gate = new();

    /// <summary>
    /// Applies the level and replaces Selenium's handlers. Safe to call from every client constructor.
    /// </summary>
    internal static void Configure(bool enabled, RavelasoLogLevel level)
    {
        lock (Gate)
        {
            Log.Handlers.Clear();

            if (!enabled)
            {
                Log.SetLevel(LogEventLevel.None);
                return;
            }

            Log.SetLevel(ToLogEventLevel(level));
            Log.Handlers.Add(new FileHandler());
        }
    }

    private static LogEventLevel ToLogEventLevel(RavelasoLogLevel level) => level switch
    {
        RavelasoLogLevel.Trace => LogEventLevel.Trace,
        RavelasoLogLevel.Debug => LogEventLevel.Debug,
        RavelasoLogLevel.Info => LogEventLevel.Info,
        RavelasoLogLevel.Warn => LogEventLevel.Warn,
        RavelasoLogLevel.Error => LogEventLevel.Error,
        _ => LogEventLevel.None
    };

    private sealed class FileHandler : ILogHandler
    {
        public void Handle(LogEvent logEvent)
        {
            RavelasoLog.WriteFileOnly(
                "Selenium",
                logEvent.Timestamp,
                logEvent.Level.ToString().ToUpperInvariant(),
                $"{logEvent.IssuedBy.Name}: {logEvent.Message}");
        }
    }
}

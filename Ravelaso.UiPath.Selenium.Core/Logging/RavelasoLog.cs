using UiPath.CodedWorkflows;

namespace Ravelaso.UiPath.Selenium.Core;

/// <summary>
/// Static logger for the library. Writes to the console and to a daily log file, and optionally to Orchestrator
/// through the UiPath coded workflow logger. Filtered by <see cref="BrowserOptions.LogLevel"/>.
/// Logging never throws: I/O and forwarding errors are ignored so they cannot fail an automation.
/// </summary>
public static class RavelasoLog
{
    private static readonly object Gate = new();
    private static bool _fileEnabled = true;
    private static string _directory = DefaultDirectory();
    private static bool _libraryEnabled = true;
    private static RavelasoLogLevel _libraryLevel = RavelasoLogLevel.Debug;
    private static Action<string, LogLevel, IDictionary<string, object>?>? _uiPathLog;

    /// <summary>
    /// Configures the file sink with the default library settings (enabled, <see cref="RavelasoLogLevel.Debug"/>).
    /// </summary>
    /// <param name="fileEnabled">Whether lines are written to the log file.</param>
    /// <param name="directory">Log folder. If null or empty, the default folder is used.</param>
    public static void Configure(bool fileEnabled, string? directory)
    {
        Configure(fileEnabled, directory, libraryEnabled: true, RavelasoLogLevel.Debug);
    }

    /// <summary>
    /// Configures the library logger. Called by <see cref="RavelasoWebClient"/> using <see cref="BrowserOptions"/>.
    /// </summary>
    /// <param name="fileEnabled">Whether lines are written to the log file.</param>
    /// <param name="directory">Log folder. If null or empty, the default folder is used.</param>
    /// <param name="libraryEnabled">If false, the library writes nothing to the console, the file, or Orchestrator.</param>
    /// <param name="libraryLevel">Most detailed level written. Lines more detailed than this are dropped.</param>
    public static void Configure(bool fileEnabled, string? directory, bool libraryEnabled, RavelasoLogLevel libraryLevel)
    {
        lock (Gate)
        {
            _fileEnabled = fileEnabled;
            _directory = string.IsNullOrWhiteSpace(directory) ? DefaultDirectory() : directory;
            _libraryEnabled = libraryEnabled;
            _libraryLevel = libraryLevel;
        }
    }

    internal static void SetUiPathLog(Action<string, LogLevel, IDictionary<string, object>?>? log)
    {
        lock (Gate)
        {
            _uiPathLog = log;
        }
    }

    public static void Trace(string message) => Write(RavelasoLogLevel.Trace, "TRACE", message, null);

    public static void Debug(string message) => Write(RavelasoLogLevel.Debug, "DEBUG", message, null);

    public static void Info(string message) => Write(RavelasoLogLevel.Info, "INFO", message, null);

    public static void Warn(string message) => Write(RavelasoLogLevel.Warn, "WARN", message, null);

    public static void Error(string message, Exception? exception = null) => Write(RavelasoLogLevel.Error, "ERROR", message, exception);

    private static string DefaultDirectory() =>
        OperatingSystem.IsWindows()
            ? @"C:\Temp\Logs"
            : Path.Combine(Path.GetTempPath(), "Logs");

    private static void Write(RavelasoLogLevel level, string tag, string message, Exception? exception)
    {
        Action<string, LogLevel, IDictionary<string, object>?>? uiPathLog;

        lock (Gate)
        {
            if (!_libraryEnabled || _libraryLevel == RavelasoLogLevel.None || level > _libraryLevel)
                return;

            uiPathLog = _uiPathLog;
        }

        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{tag}] {message}";
        if (exception != null)
            line += Environment.NewLine + exception;

        Console.WriteLine(line);
        WriteToFile(line);
        ForwardToUiPath(uiPathLog, level, message, exception);
    }

    private static void ForwardToUiPath(Action<string, LogLevel, IDictionary<string, object>?>? log, RavelasoLogLevel level, string message, Exception? exception)
    {
        if (log is null)
            return;

        var uiPathLevel = UiPathLogMapper.Map(level);
        if (uiPathLevel is null)
            return;

        var text = exception is null ? message : message + Environment.NewLine + exception;

        try
        {
            log(UiPathLogMapper.Truncate(text), uiPathLevel.Value, null);
        }
        catch
        {
            // Forwarding must never fail the automation.
        }
    }

    private static void WriteToFile(string line)
    {
        lock (Gate)
        {
            if (!_fileEnabled)
                return;

            try
            {
                Directory.CreateDirectory(_directory);
                var file = Path.Combine(_directory, $"ravelaso-{DateTime.Now:yyyyMMdd}.log");
                File.AppendAllText(file, line + Environment.NewLine);
            }
            catch
            {
                // Logging must never fail the automation.
            }
        }
    }
}

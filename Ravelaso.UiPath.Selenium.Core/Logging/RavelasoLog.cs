namespace Ravelaso.UiPath.Selenium.Core;

/// <summary>
/// Static logger that writes to the console and to a daily log file.
/// Logging never throws: file I/O errors are ignored so they cannot fail an automation.
/// </summary>
public static class RavelasoLog
{
    private static readonly object Gate = new();
    private static bool _fileEnabled = true;
    private static string _directory = DefaultDirectory();

    /// <summary>
    /// Configures the file sink. Called by <see cref="RavelasoWebClient"/> using <see cref="BrowserOptions"/>.
    /// </summary>
    /// <param name="fileEnabled">Whether lines are written to the log file.</param>
    /// <param name="directory">Log folder. If null or empty, the default folder is used.</param>
    public static void Configure(bool fileEnabled, string? directory)
    {
        lock (Gate)
        {
            _fileEnabled = fileEnabled;
            _directory = string.IsNullOrWhiteSpace(directory) ? DefaultDirectory() : directory;
        }
    }

    public static void Info(string message) => Write("INFO", message, null);

    public static void Warn(string message) => Write("WARN", message, null);

    public static void Error(string message, Exception? exception = null) => Write("ERROR", message, exception);

    private static string DefaultDirectory() =>
        OperatingSystem.IsWindows()
            ? @"C:\Temp\Logs"
            : Path.Combine(Path.GetTempPath(), "Logs");

    private static void Write(string level, string message, Exception? exception)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}";
        if (exception != null)
            line += Environment.NewLine + exception;

        Console.WriteLine(line);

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

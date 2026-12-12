using System.Text;

namespace StudyProgress.Core.Services;

public enum LogLevel
{
    Info,
    Warning,
    Error
}

public sealed class AppLoggerService
{
    private readonly string _logFilePath;
    private readonly object _syncRoot = new();

    public AppLoggerService(string logFilePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(logFilePath);
        _logFilePath = logFilePath;
    }

    public string LogFilePath => _logFilePath;

    public void Log(LogLevel level, string message, Exception? exception = null)
    {
        if (string.IsNullOrWhiteSpace(message) && exception is null)
            return;

        string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
        var sb = new StringBuilder();
        sb.Append($"[{timestamp}] [{level.ToString().ToUpperInvariant()}] {message}");

        if (exception is not null)
        {
            sb.Append($" | {exception.GetType().Name}: {exception.Message}");
        }

        lock (_syncRoot)
        {
            string? directory = Path.GetDirectoryName(_logFilePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.AppendAllText(_logFilePath, sb + Environment.NewLine, Encoding.UTF8);
        }
    }

    public void Info(string message) => Log(LogLevel.Info, message);

    public void Warn(string message, Exception? exception = null) => Log(LogLevel.Warning, message, exception);

    public void Error(string message, Exception? exception = null) => Log(LogLevel.Error, message, exception);
}
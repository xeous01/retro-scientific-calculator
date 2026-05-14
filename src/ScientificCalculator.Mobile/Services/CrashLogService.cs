using System.Text;

namespace ScientificCalculator.Mobile.Services;

public sealed class CrashLogService : ICrashLogService
{
    public CrashLogService()
        : this(Path.Combine(FileSystem.AppDataDirectory, "crash.log"))
    {
    }

    internal CrashLogService(string logFilePath)
    {
        LogFilePath = logFilePath;
    }

    public string LogFilePath { get; }

    public bool HasCrashLog()
    {
        return File.Exists(LogFilePath) && new FileInfo(LogFilePath).Length > 0;
    }

    public async Task WriteAsync(Exception exception, string source, CancellationToken cancellationToken = default)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LogFilePath) ?? ".");
            var builder = new StringBuilder()
                .AppendLine($"[{DateTimeOffset.UtcNow:O}] {source}")
                .AppendLine(exception.ToString())
                .AppendLine();

            await File.AppendAllTextAsync(LogFilePath, builder.ToString(), cancellationToken);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            // Last-resort crash logging must never create a second crash path.
        }
    }
}

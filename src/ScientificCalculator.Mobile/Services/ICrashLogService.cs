namespace ScientificCalculator.Mobile.Services;

public interface ICrashLogService
{
    string LogFilePath { get; }

    bool HasCrashLog();

    Task WriteAsync(Exception exception, string source, CancellationToken cancellationToken = default);
}

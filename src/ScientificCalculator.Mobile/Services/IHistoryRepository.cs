using Calculator.Core;
using System.Text.Json;

namespace ScientificCalculator.Mobile.Services;

public interface IHistoryRepository
{
    Task<IReadOnlyList<StandardHistoryEntry>> LoadAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(IEnumerable<StandardHistoryEntry> entries, CancellationToken cancellationToken = default);

    Task ClearAsync(CancellationToken cancellationToken = default);
}

public sealed class JsonHistoryRepository : IHistoryRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly SemaphoreSlim saveLock = new(1, 1);
    private readonly string historyFilePath;
    private CancellationTokenSource? pendingSave;

    public JsonHistoryRepository()
        : this(Path.Combine(FileSystem.AppDataDirectory, "history.json"))
    {
    }

    public JsonHistoryRepository(string historyFilePath)
    {
        this.historyFilePath = historyFilePath;
    }

    public async Task<IReadOnlyList<StandardHistoryEntry>> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(historyFilePath))
        {
            return [];
        }

        try
        {
            await using var stream = File.OpenRead(historyFilePath);
            var entries = await JsonSerializer.DeserializeAsync<List<StandardHistoryEntry>>(stream, JsonOptions, cancellationToken);
            return entries ?? [];
        }
        catch (JsonException)
        {
            File.Delete(historyFilePath);
            return [];
        }
        catch (IOException)
        {
            return [];
        }
    }

    public async Task SaveAsync(IEnumerable<StandardHistoryEntry> entries, CancellationToken cancellationToken = default)
    {
        pendingSave?.Cancel();
        pendingSave?.Dispose();
        pendingSave = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var token = pendingSave.Token;
        var snapshot = entries.ToList();

        try
        {
            await Task.Delay(500, token);
            await saveLock.WaitAsync(token);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(historyFilePath) ?? ".");
                await using var stream = File.Create(historyFilePath);
                await JsonSerializer.SerializeAsync(stream, snapshot, JsonOptions, token);
            }
            finally
            {
                saveLock.Release();
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
        }
        catch (IOException)
        {
        }
    }

    public Task ClearAsync(CancellationToken cancellationToken = default)
    {
        pendingSave?.Cancel();
        if (File.Exists(historyFilePath))
        {
            File.Delete(historyFilePath);
        }

        return Task.CompletedTask;
    }
}

using Calculator.Core;
using System.Text.Json;

namespace ScientificCalculator.Mobile.Services;

public sealed class JsonHistoryRepository : IHistoryRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly SemaphoreSlim saveLock = new(1, 1);
    private readonly object ctsLock = new();
    private readonly string historyFilePath;
    private CancellationTokenSource? pendingSave;

#if ANDROID || IOS || MACCATALYST || WINDOWS || TIZEN
    public JsonHistoryRepository()
        : this(Path.Combine(FileSystem.AppDataDirectory, "history.json"))
    {
    }
#endif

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
        var snapshot = entries.ToList();
        CancellationTokenSource nextCts;
        CancellationToken token;
        CancellationTokenSource? previous;
        lock (ctsLock)
        {
            previous = pendingSave;
            nextCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            pendingSave = nextCts;
            token = nextCts.Token;
        }

        if (previous is not null)
        {
            try
            {
                previous.Cancel();
            }
            catch (ObjectDisposedException)
            {
            }
            finally
            {
                previous.Dispose();
            }
        }

        try
        {
            await Task.Delay(1000, token);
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
        CancellationTokenSource? previous;
        lock (ctsLock)
        {
            previous = pendingSave;
            pendingSave = null;
        }

        if (previous is not null)
        {
            try
            {
                previous.Cancel();
            }
            catch (ObjectDisposedException)
            {
            }
            finally
            {
                previous.Dispose();
            }
        }

        if (File.Exists(historyFilePath))
        {
            File.Delete(historyFilePath);
        }

        return Task.CompletedTask;
    }
}

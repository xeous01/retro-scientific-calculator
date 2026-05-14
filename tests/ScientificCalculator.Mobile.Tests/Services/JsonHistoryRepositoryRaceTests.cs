using Calculator.Core;
using ScientificCalculator.Mobile.Services;

namespace ScientificCalculator.Mobile.Tests.Services;

public sealed class JsonHistoryRepositoryRaceTests : IDisposable
{
    private readonly string tempFilePath = Path.Combine(Path.GetTempPath(), $"history-race-{Guid.NewGuid():N}.json");

    public void Dispose()
    {
        if (File.Exists(tempFilePath))
        {
            File.Delete(tempFilePath);
        }
    }

    [Fact]
    public async Task SaveAsync_ConcurrentCalls_DoNotThrowObjectDisposed()
    {
        var repository = new JsonHistoryRepository(tempFilePath);
        var tasks = new List<Task>();
        for (var i = 0; i < 50; i++)
        {
            var iteration = i;
            tasks.Add(Task.Run(() => repository.SaveAsync(
            [
                new StandardHistoryEntry($"{iteration}+1", iteration.ToString(), DateTimeOffset.UtcNow, string.Empty)
            ])));
        }

        await Task.WhenAll(tasks);
        // Give the debounce a chance to settle the final write.
        await Task.Delay(700);

        var entries = await repository.LoadAsync();
        Assert.Single(entries);
    }

    [Fact]
    public async Task ClearAsync_CancelsPendingSave()
    {
        var repository = new JsonHistoryRepository(tempFilePath);
        var saveTask = repository.SaveAsync(
        [
            new StandardHistoryEntry("99+1", "100", DateTimeOffset.UtcNow, string.Empty)
        ]);

        await repository.ClearAsync();
        await saveTask;

        Assert.False(File.Exists(tempFilePath));
        var entries = await repository.LoadAsync();
        Assert.Empty(entries);
    }
}

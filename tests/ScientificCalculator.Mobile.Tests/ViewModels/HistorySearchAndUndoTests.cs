using Calculator.Core;
using ScientificCalculator.Mobile.Services;
using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile.Tests.ViewModels;

public sealed class HistorySearchAndUndoTests
{
    [Fact]
    public async Task FilteredHistory_FiltersByExpression()
    {
        var vm = await CreateViewModelWithHistory(
            new StandardHistoryEntry("1024*768", "786432", DateTimeOffset.Now, string.Empty),
            new StandardHistoryEntry("2+2", "4", DateTimeOffset.Now, string.Empty));

        vm.HistorySearchQuery = "768";

        var filtered = vm.FilteredHistory;
        Assert.Single(filtered);
        Assert.Equal("1024*768", filtered[0].Expression);
    }

    [Fact]
    public async Task FilteredHistory_EmptyQuery_ReturnsAll()
    {
        var vm = await CreateViewModelWithHistory(
            new StandardHistoryEntry("1+1", "2", DateTimeOffset.Now, string.Empty),
            new StandardHistoryEntry("3+3", "6", DateTimeOffset.Now, string.Empty));

        vm.HistorySearchQuery = string.Empty;

        Assert.Equal(2, vm.FilteredHistory.Count);
    }

    [Fact]
    public async Task FilteredHistory_FiltersByNote()
    {
        var vm = await CreateViewModelWithHistory(
            new StandardHistoryEntry("1+1", "2", DateTimeOffset.Now, "tax"),
            new StandardHistoryEntry("9*9", "81", DateTimeOffset.Now, "area"));

        vm.HistorySearchQuery = "area";

        var filtered = vm.FilteredHistory;
        Assert.Single(filtered);
        Assert.Equal("9*9", filtered[0].Expression);
    }

    [Fact]
    public void Clear_StoresSnapshot_AndUndoRestoresExpression()
    {
        var vm = CreateViewModel();
        vm.PressKeyCommand.Execute("1");
        vm.PressKeyCommand.Execute("2");
        vm.PressKeyCommand.Execute("+");
        vm.PressKeyCommand.Execute("3");

        vm.ClearCommand.Execute(null);

        Assert.True(vm.IsToastActionVisible);
        Assert.True(vm.IsToastVisible);

        vm.UndoClearCommand.Execute(null);

        Assert.Contains("12", vm.Expression);
        Assert.False(vm.IsToastActionVisible);
    }

    [Fact]
    public void UndoClear_NoSnapshot_IsNoop()
    {
        var vm = CreateViewModel();

        vm.UndoClearCommand.Execute(null);

        Assert.False(vm.IsToastActionVisible);
    }

    [Fact]
    public async Task PasteExpression_SanitizesAndAppendsToExpression()
    {
        var clipboard = new ScriptedClipboard("abc 1+2 ;'<>");
        var vm = CreateViewModel(clipboard);

        await vm.PasteExpressionCommand.ExecuteAsync(null);

        Assert.Contains("1+2", vm.Expression);
    }

    [Fact]
    public async Task PasteExpression_EmptyClipboard_DoesNotChangeExpression()
    {
        var clipboard = new ScriptedClipboard(string.Empty);
        var vm = CreateViewModel(clipboard);

        await vm.PasteExpressionCommand.ExecuteAsync(null);

        Assert.Empty(vm.Expression);
    }

    private static async Task<MainViewModel> CreateViewModelWithHistory(params StandardHistoryEntry[] entries)
    {
        var repo = new RecordingHistoryRepository(entries);
        var vm = CreateViewModel(historyRepository: repo);
        await vm.LoadHistoryAsync();
        return vm;
    }

    private static MainViewModel CreateViewModel(IClipboardService? clipboard = null, RecordingHistoryRepository? historyRepository = null)
    {
        return new MainViewModel(
            new CalculatorEngineFactory(),
            historyRepository ?? new RecordingHistoryRepository(),
            new DisplayFormatter(),
            new NoopNavigationService(),
            new StubDialogs(),
            clipboard: clipboard);
    }

    private sealed class ScriptedClipboard : IClipboardService
    {
        private readonly string text;

        public ScriptedClipboard(string text)
        {
            this.text = text;
        }

        public Task SetTextAsync(string text) => Task.CompletedTask;

        public Task<string?> GetTextAsync() => Task.FromResult<string?>(string.IsNullOrEmpty(text) ? null : text);
    }

    private sealed class RecordingHistoryRepository : IHistoryRepository
    {
        private readonly List<StandardHistoryEntry> entries;

        public RecordingHistoryRepository(IEnumerable<StandardHistoryEntry>? initialEntries = null)
        {
            entries = initialEntries?.ToList() ?? [];
        }

        public Task<IReadOnlyList<StandardHistoryEntry>> LoadAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<StandardHistoryEntry>>(entries);

        public Task SaveAsync(IEnumerable<StandardHistoryEntry> nextEntries, CancellationToken cancellationToken = default)
        {
            entries.Clear();
            entries.AddRange(nextEntries);
            return Task.CompletedTask;
        }

        public Task ClearAsync(CancellationToken cancellationToken = default)
        {
            entries.Clear();
            return Task.CompletedTask;
        }
    }

    private sealed class NoopNavigationService : INavigationService
    {
        public Task GoToAsync(string route) => Task.CompletedTask;
    }

    private sealed class StubDialogs : IMainPageDialogs
    {
        public Task<bool> ConfirmClearHistoryAsync() => Task.FromResult(false);

        public Task<string?> EditCurrentMemoAsync(string message, string initialValue)
            => Task.FromResult<string?>(null);

        public Task<string?> EditHistoryNoteAsync(StandardHistoryEntry entry)
            => Task.FromResult<string?>(null);

        public Task<string?> PickToolAsync() => Task.FromResult<string?>(null);
    }
}

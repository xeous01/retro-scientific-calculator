using Calculator.Core;
using ScientificCalculator.Mobile.Services;
using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile.Tests.Scenarios;

public sealed class MainViewModelScenarioTests
{
    [Fact]
    public void Scenario_ResultThenDigitStartsFreshExpression()
    {
        var viewModel = CreateViewModel();

        Press(viewModel, "1", "+", "2", "=");
        Press(viewModel, "4", "=");

        Assert.Equal("4", viewModel.Display);
        Assert.Equal("4", viewModel.ExpandedHistory[0].Expression);
    }

    [Fact]
    public void Scenario_InvalidContinuationKeepsLastValidPreview()
    {
        var viewModel = CreateViewModel();

        Press(viewModel, "1", "0", "0", "0", "+", "2", "+", "(");

        Assert.Equal("1,002", viewModel.Display);
    }

    [Fact]
    public async Task Scenario_MemoIsAppliedToNextHistoryEntry()
    {
        var dialogs = new FakeMainPageDialogs { CurrentMemoResult = "tax note" };
        var viewModel = CreateViewModel(dialogs: dialogs);

        await viewModel.EditMemoCommand.ExecuteAsync(null);
        Press(viewModel, "5", "+", "5", "=");

        Assert.Equal("tax note", viewModel.ExpandedHistory[0].Note);
        Assert.False(viewModel.HasMemo);
    }

    [Fact]
    public void Scenario_HistoryEntryCanBeReusedAndDeleted()
    {
        var viewModel = CreateViewModel();

        Press(viewModel, "4", "+", "6", "=");
        var entry = viewModel.ExpandedHistory[0].Entry;
        viewModel.UseHistoryEntryCommand.Execute(entry);
        viewModel.DeleteHistoryEntryCommand.Execute(entry);

        Assert.Equal("4+6", viewModel.Expression);
        Assert.Empty(viewModel.ExpandedHistory);
    }

    [Fact]
    public async Task Scenario_HistoryCanBeClearedAfterConfirmation()
    {
        var repository = new FakeHistoryRepository();
        var dialogs = new FakeMainPageDialogs { ConfirmClearHistoryResult = true };
        var viewModel = CreateViewModel(repository, dialogs: dialogs);

        Press(viewModel, "8", "+", "1", "=");
        await viewModel.ClearHistoryCommand.ExecuteAsync(null);

        Assert.Empty(viewModel.ExpandedHistory);
        Assert.True(repository.WasCleared);
    }

    [Fact]
    public async Task Scenario_HistoryClearCanBeCancelled()
    {
        var dialogs = new FakeMainPageDialogs { ConfirmClearHistoryResult = false };
        var viewModel = CreateViewModel(dialogs: dialogs);

        Press(viewModel, "8", "+", "1", "=");
        await viewModel.ClearHistoryCommand.ExecuteAsync(null);

        Assert.Single(viewModel.ExpandedHistory);
    }

    [Fact]
    public void Scenario_AngleModeChangesTrigPreview()
    {
        var viewModel = CreateViewModel();

        Press(viewModel, "sin", "9", "0", ")");
        var degreePreview = viewModel.Display;
        viewModel.ToggleAngleCommand.Execute(null);

        Assert.Equal("1", degreePreview);
        Assert.NotEqual(degreePreview, viewModel.Display);
        Assert.Equal(AngleMode.Radians, viewModel.AngleMode);
    }

    [Fact]
    public void Scenario_ScientificModeAndLandscapeAreIndependent()
    {
        var viewModel = CreateViewModel();

        viewModel.ToggleScientificCommand.Execute(null);
        viewModel.SetIsLandscape(true);

        Assert.True(viewModel.IsScientificMode);
        Assert.True(viewModel.IsLandscape);
    }

    [Fact]
    public async Task Scenario_LoadHistoryPreservesMostRecentEntry()
    {
        var repository = new FakeHistoryRepository(
            [new StandardHistoryEntry("9+1", "10", DateTimeOffset.Now)]);
        var viewModel = CreateViewModel(repository);

        await viewModel.LoadHistoryAsync();
        viewModel.OpenHistoryCommand.Execute(null);

        Assert.Equal("9+1", viewModel.ExpandedHistory[0].Expression);
        Assert.Contains("9+1 = 10", viewModel.MiniHistoryPreview);
    }

    [Fact]
    public void Scenario_BackspaceAfterPreviewKeepsUsableExpression()
    {
        var viewModel = CreateViewModel();

        Press(viewModel, "1", "+", "2");
        viewModel.BackspaceCommand.Execute(null);
        Press(viewModel, "3", "=");

        Assert.Equal("4", viewModel.Display);
    }

    [Fact]
    public void Scenario_ReciprocalWrapsCurrentExpression()
    {
        var viewModel = CreateViewModel();

        Press(viewModel, "2", "+", "2", "1/x", "=");

        Assert.Equal("0.25", viewModel.Display);
    }

    [Fact]
    public async Task Scenario_SettingsNavigationUsesRegisteredRoute()
    {
        var navigation = new FakeNavigationService();
        var viewModel = CreateViewModel(navigationService: navigation);

        await viewModel.OpenSettingsCommand.ExecuteAsync(null);

        Assert.Equal("settings", navigation.LastRoute);
    }

    private static MainViewModel CreateViewModel(
        FakeHistoryRepository? historyRepository = null,
        FakeNavigationService? navigationService = null,
        FakeMainPageDialogs? dialogs = null)
    {
        return new MainViewModel(
            new CalculatorEngineFactory(),
            historyRepository ?? new FakeHistoryRepository(),
            new DisplayFormatter(),
            navigationService ?? new FakeNavigationService(),
            dialogs ?? new FakeMainPageDialogs());
    }

    private static void Press(MainViewModel viewModel, params string[] keys)
    {
        foreach (var key in keys)
        {
            viewModel.PressKeyCommand.Execute(key);
        }
    }

    private sealed class FakeHistoryRepository(IReadOnlyList<StandardHistoryEntry>? initialEntries = null) : IHistoryRepository
    {
        private readonly List<StandardHistoryEntry> entries = initialEntries?.ToList() ?? [];

        public bool WasCleared { get; private set; }

        public Task<IReadOnlyList<StandardHistoryEntry>> LoadAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<StandardHistoryEntry>>(entries);
        }

        public Task SaveAsync(IEnumerable<StandardHistoryEntry> nextEntries, CancellationToken cancellationToken = default)
        {
            entries.Clear();
            entries.AddRange(nextEntries);
            return Task.CompletedTask;
        }

        public Task ClearAsync(CancellationToken cancellationToken = default)
        {
            WasCleared = true;
            entries.Clear();
            return Task.CompletedTask;
        }
    }

    private sealed class FakeNavigationService : INavigationService
    {
        public string? LastRoute { get; private set; }

        public Task GoToAsync(string route)
        {
            LastRoute = route;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeMainPageDialogs : IMainPageDialogs
    {
        public bool ConfirmClearHistoryResult { get; init; }

        public string? CurrentMemoResult { get; init; }

        public Task<bool> ConfirmClearHistoryAsync()
        {
            return Task.FromResult(ConfirmClearHistoryResult);
        }

        public Task<string?> EditCurrentMemoAsync(string message, string initialValue)
        {
            return Task.FromResult(CurrentMemoResult);
        }

        public Task<string?> EditHistoryNoteAsync(StandardHistoryEntry entry)
        {
            return Task.FromResult<string?>(null);
        }

        public Task<string?> PickToolAsync()
        {
            return Task.FromResult<string?>(null);
        }
    }
}

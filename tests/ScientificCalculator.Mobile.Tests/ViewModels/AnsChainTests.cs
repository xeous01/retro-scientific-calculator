using Calculator.Core;
using ScientificCalculator.Mobile.Services;
using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile.Tests.ViewModels;

public sealed class AnsChainTests
{
    [Fact]
    public void OperatorAfterEquals_ChainsFromLastResult()
    {
        var vm = CreateViewModel();
        vm.PressKeyCommand.Execute("1");
        vm.PressKeyCommand.Execute("0");
        vm.PressKeyCommand.Execute("+");
        vm.PressKeyCommand.Execute("5");
        vm.PressKeyCommand.Execute("=");

        Assert.Equal("15", vm.Display);

        vm.PressKeyCommand.Execute("+");
        vm.PressKeyCommand.Execute("2");
        vm.PressKeyCommand.Execute("=");

        Assert.Equal("17", vm.Display);
    }

    [Fact]
    public void DigitAfterEquals_StartsFreshExpression()
    {
        var vm = CreateViewModel();
        vm.PressKeyCommand.Execute("3");
        vm.PressKeyCommand.Execute("=");

        vm.PressKeyCommand.Execute("9");

        Assert.Equal("9", vm.Expression);
    }

    private static MainViewModel CreateViewModel()
    {
        return new MainViewModel(
            new CalculatorEngineFactory(),
            new EmptyHistoryRepository(),
            new DisplayFormatter(),
            new NoopNavigationService(),
            new StubDialogs());
    }

    private sealed class EmptyHistoryRepository : IHistoryRepository
    {
        public Task<IReadOnlyList<StandardHistoryEntry>> LoadAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<StandardHistoryEntry>>([]);

        public Task SaveAsync(IEnumerable<StandardHistoryEntry> nextEntries, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task ClearAsync(CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private sealed class NoopNavigationService : INavigationService
    {
        public Task GoToAsync(string route) => Task.CompletedTask;
    }

    private sealed class StubDialogs : IMainPageDialogs
    {
        public Task<bool> ConfirmClearHistoryAsync() => Task.FromResult(false);

        public Task<string?> EditCurrentMemoAsync(string message, string initialValue) => Task.FromResult<string?>(null);

        public Task<string?> EditHistoryNoteAsync(StandardHistoryEntry entry) => Task.FromResult<string?>(null);

        public Task<string?> PickToolAsync() => Task.FromResult<string?>(null);
    }
}

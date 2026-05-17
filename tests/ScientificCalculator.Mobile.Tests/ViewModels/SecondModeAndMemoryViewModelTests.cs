using Calculator.Core;
using ScientificCalculator.Mobile.Services;
using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile.Tests.ViewModels;

public sealed class SecondModeAndMemoryViewModelTests
{
    [Fact]
    public void Press_2nd_TogglesIsSecondMode()
    {
        var vm = CreateViewModel();

        vm.PressKeyCommand.Execute("2nd");
        Assert.True(vm.IsSecondMode);

        vm.PressKeyCommand.Execute("2nd");
        Assert.False(vm.IsSecondMode);
    }

    [Fact]
    public void SecondMode_Sin_BecomesAsin()
    {
        var vm = CreateViewModel();
        vm.PressKeyCommand.Execute("2nd");
        vm.PressKeyCommand.Execute("sin");

        Assert.Contains("asin(", vm.Expression);
    }

    [Fact]
    public void SecondMode_Log_BecomesTenToTheX()
    {
        var vm = CreateViewModel();
        vm.PressKeyCommand.Execute("2nd");
        vm.PressKeyCommand.Execute("log");

        Assert.Contains("10^(", vm.Expression);
    }

    [Fact]
    public void SecondMode_AutoExits_AfterFunctionKey()
    {
        var vm = CreateViewModel();
        vm.PressKeyCommand.Execute("2nd");
        Assert.True(vm.IsSecondMode);

        vm.PressKeyCommand.Execute("sin");

        Assert.False(vm.IsSecondMode);
    }

    [Fact]
    public void Press_MS_SetsHasMemoryRegister()
    {
        var vm = CreateViewModel();
        vm.PressKeyCommand.Execute("1");
        vm.PressKeyCommand.Execute("2");

        vm.PressKeyCommand.Execute("MS");

        Assert.True(vm.HasMemoryRegister);
        Assert.Equal("MEM", vm.MemoryIndicatorText);
    }

    [Fact]
    public void Press_MR_AfterMS_RecallsValueIntoExpression()
    {
        var vm = CreateViewModel();
        vm.PressKeyCommand.Execute("5");
        vm.PressKeyCommand.Execute("0");
        vm.PressKeyCommand.Execute("MS");
        vm.PressKeyCommand.Execute("AC");

        vm.PressKeyCommand.Execute("MR");

        Assert.Contains("50", vm.Expression);
    }

    [Fact]
    public void Press_MC_ClearsHasMemoryRegister()
    {
        var vm = CreateViewModel();
        vm.PressKeyCommand.Execute("1");
        vm.PressKeyCommand.Execute("MS");
        Assert.True(vm.HasMemoryRegister);

        vm.PressKeyCommand.Execute("MC");

        Assert.False(vm.HasMemoryRegister);
        Assert.Equal(string.Empty, vm.MemoryIndicatorText);
    }

    private static MainViewModel CreateViewModel()
    {
        return new MainViewModel(
            new CalculatorEngineFactory(),
            new InMemoryHistoryRepository(),
            new DisplayFormatter(),
            new NoopNavigationService(),
            new StubDialogs());
    }

    private sealed class InMemoryHistoryRepository : IHistoryRepository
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

        public Task<string?> EditCurrentMemoAsync(string message, string initialValue)
            => Task.FromResult<string?>(null);

        public Task<string?> EditHistoryNoteAsync(StandardHistoryEntry entry)
            => Task.FromResult<string?>(null);

        public Task<string?> PickToolAsync() => Task.FromResult<string?>(null);
    }
}

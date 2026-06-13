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
    public void Press_MAdd_SetsHasMemoryRegister()
    {
        var vm = CreateViewModel();
        vm.PressKeyCommand.Execute("1");
        vm.PressKeyCommand.Execute("2");

        vm.PressKeyCommand.Execute("M+");

        Assert.True(vm.HasMemoryRegister);
        Assert.Equal("M=12", vm.MemoryIndicatorText);
    }

    [Fact]
    public void Press_MAdd_ShowsFormattedMemoryValue()
    {
        var vm = CreateViewModel();
        vm.PressKeyCommand.Execute("3");
        vm.PressKeyCommand.Execute("6");
        vm.PressKeyCommand.Execute("2");
        vm.PressKeyCommand.Execute("5");

        vm.PressKeyCommand.Execute("M+");

        Assert.True(vm.HasMemoryRegister);
        Assert.Equal("M=3,625", vm.MemoryIndicatorText);
    }

    [Fact]
    public void Press_MAdd_PreservesPreviewResultWhenExpressionWasNotApplied()
    {
        var vm = CreateViewModel();
        vm.PressKeyCommand.Execute("2");
        vm.PressKeyCommand.Execute("+");
        vm.PressKeyCommand.Execute("3");
        Assert.Equal("5", vm.Display);

        vm.PressKeyCommand.Execute("M+");

        Assert.True(vm.HasMemoryRegister);
        Assert.Equal("M=5", vm.MemoryIndicatorText);
        Assert.Equal("5", vm.Display);
    }

    [Fact]
    public void Press_MAdd_And_MSub_RaiseMemoryIndicatorTextChangeWhenMemoryAlreadyExists()
    {
        var vm = CreateViewModel();
        var changes = new List<string?>();
        vm.PropertyChanged += (_, args) => changes.Add(args.PropertyName);
        vm.PressKeyCommand.Execute("1");
        vm.PressKeyCommand.Execute("0");
        vm.PressKeyCommand.Execute("M+");
        changes.Clear();

        vm.PressKeyCommand.Execute("AC");
        vm.PressKeyCommand.Execute("5");
        vm.PressKeyCommand.Execute("M+");

        Assert.Equal("M=15", vm.MemoryIndicatorText);
        Assert.Contains(nameof(MainViewModel.MemoryIndicatorText), changes);

        changes.Clear();
        vm.PressKeyCommand.Execute("AC");
        vm.PressKeyCommand.Execute("3");
        vm.PressKeyCommand.Execute("M-");

        Assert.Equal("M=12", vm.MemoryIndicatorText);
        Assert.Contains(nameof(MainViewModel.MemoryIndicatorText), changes);
    }

    [Fact]
    public void Press_MR_AfterMAdd_RecallsValueIntoExpression()
    {
        var vm = CreateViewModel();
        vm.PressKeyCommand.Execute("5");
        vm.PressKeyCommand.Execute("0");
        vm.PressKeyCommand.Execute("M+");
        vm.PressKeyCommand.Execute("AC");

        vm.PressKeyCommand.Execute("MR");

        Assert.Contains("50", vm.Expression);
    }

    [Fact]
    public void Press_MR_AfterApply_StartsFreshWithMemoryValue()
    {
        var vm = CreateViewModel();
        vm.PressKeyCommand.Execute("2");
        vm.PressKeyCommand.Execute("3");
        vm.PressKeyCommand.Execute("M+");
        vm.PressKeyCommand.Execute("AC");
        vm.PressKeyCommand.Execute("5");
        vm.PressKeyCommand.Execute("6");
        vm.PressKeyCommand.Execute("×");
        vm.PressKeyCommand.Execute("3");
        vm.PressKeyCommand.Execute("6");
        vm.PressKeyCommand.Execute("=");

        vm.PressKeyCommand.Execute("MR");

        Assert.Equal("23", vm.Expression);
        Assert.Equal("23", vm.Display);
    }

    [Fact]
    public void Press_MR_ThenDigit_StartsFreshExpression()
    {
        var vm = CreateViewModel();
        vm.PressKeyCommand.Execute("2");
        vm.PressKeyCommand.Execute("3");
        vm.PressKeyCommand.Execute("M+");
        vm.PressKeyCommand.Execute("AC");

        vm.PressKeyCommand.Execute("MR");
        vm.PressKeyCommand.Execute("5");

        Assert.Equal("5", vm.Expression);
        Assert.Equal("5", vm.Display);
    }

    [Fact]
    public void Press_MR_WhileEditing_ReplacesExpressionWithMemoryValue()
    {
        var vm = CreateViewModel();
        vm.PressKeyCommand.Execute("2");
        vm.PressKeyCommand.Execute("3");
        vm.PressKeyCommand.Execute("M+");
        vm.PressKeyCommand.Execute("AC");
        vm.PressKeyCommand.Execute("5");
        vm.PressKeyCommand.Execute("6");
        vm.PressKeyCommand.Execute("×");
        vm.PressKeyCommand.Execute("3");
        vm.PressKeyCommand.Execute("6");
        vm.BeginExpressionEditing();
        vm.ExpressionCursorPosition = 2;

        vm.PressKeyCommand.Execute("MR");

        Assert.False(vm.IsExpressionEditing);
        Assert.Equal("23", vm.Expression);
        Assert.Equal("23", vm.Display);
        Assert.Equal(vm.Expression.Length, vm.ExpressionCursorPosition);
    }

    [Fact]
    public void Press_MC_ThenDigit_StartsFreshExpression()
    {
        var vm = CreateViewModel();
        vm.PressKeyCommand.Execute("2");
        vm.PressKeyCommand.Execute("3");
        vm.PressKeyCommand.Execute("M+");
        vm.PressKeyCommand.Execute("AC");
        vm.PressKeyCommand.Execute("5");
        vm.PressKeyCommand.Execute("6");

        vm.PressKeyCommand.Execute("MC");
        vm.PressKeyCommand.Execute("8");

        Assert.Equal("8", vm.Expression);
        Assert.Equal("8", vm.Display);
        Assert.False(vm.HasMemoryRegister);
    }

    [Fact]
    public void Press_MSub_SubtractsFromMemoryRegister()
    {
        var vm = CreateViewModel();
        vm.PressKeyCommand.Execute("1");
        vm.PressKeyCommand.Execute("0");
        vm.PressKeyCommand.Execute("M+");
        vm.PressKeyCommand.Execute("AC");
        vm.PressKeyCommand.Execute("3");

        vm.PressKeyCommand.Execute("M-");
        vm.PressKeyCommand.Execute("AC");
        vm.PressKeyCommand.Execute("MR");

        Assert.Contains("7", vm.Expression);
    }

    [Fact]
    public void Press_MC_ClearsHasMemoryRegister()
    {
        var vm = CreateViewModel();
        vm.PressKeyCommand.Execute("1");
        vm.PressKeyCommand.Execute("M+");
        Assert.True(vm.HasMemoryRegister);

        vm.PressKeyCommand.Execute("MC");

        Assert.False(vm.HasMemoryRegister);
        Assert.Equal(string.Empty, vm.MemoryIndicatorText);
    }

    [Fact]
    public void Constructor_RestoresPersistedMemoryRegister()
    {
        var memoryStore = new InMemoryRegisterStore();
        var first = CreateViewModel(memoryStore);
        first.PressKeyCommand.Execute("1");
        first.PressKeyCommand.Execute("2");
        first.PressKeyCommand.Execute("M+");

        var second = CreateViewModel(memoryStore);
        second.PressKeyCommand.Execute("MR");

        Assert.True(second.HasMemoryRegister);
        Assert.Equal("M=12", second.MemoryIndicatorText);
        Assert.Equal("12", second.Expression);
    }

    [Fact]
    public void Constructor_RestoresPersistedScientificMemoryRegister()
    {
        var memoryStore = new InMemoryRegisterStore();
        memoryStore.Save("1E+100");

        var vm = CreateViewModel(memoryStore);

        Assert.True(vm.HasMemoryRegister);
        Assert.Equal("M=1E+100", vm.MemoryIndicatorText);
    }

    [Fact]
    public void Press_MC_ClearsPersistedMemoryRegister()
    {
        var memoryStore = new InMemoryRegisterStore();
        var first = CreateViewModel(memoryStore);
        first.PressKeyCommand.Execute("9");
        first.PressKeyCommand.Execute("M+");
        first.PressKeyCommand.Execute("MC");

        var second = CreateViewModel(memoryStore);

        Assert.False(second.HasMemoryRegister);
        Assert.Equal(string.Empty, second.MemoryIndicatorText);
    }

    private static MainViewModel CreateViewModel(IMemoryRegisterStore? memoryRegisterStore = null)
    {
        return new MainViewModel(
            new CalculatorEngineFactory(),
            new InMemoryHistoryRepository(),
            new DisplayFormatter(),
            new NoopNavigationService(),
            new StubDialogs(),
            memoryRegisterStore: memoryRegisterStore);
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

    private sealed class InMemoryRegisterStore : IMemoryRegisterStore
    {
        private MemoryRegisterSnapshot snapshot;

        public MemoryRegisterSnapshot Load() => snapshot;

        public void Save(string valueText) => snapshot = new MemoryRegisterSnapshot(true, valueText);

        public void Clear() => snapshot = default;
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

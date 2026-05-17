using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile.Tests.ViewModels;

public sealed class ProgrammerViewModelTests
{
    [Fact]
    public void EnterDecimalDigits_UpdatesAllBaseDisplays()
    {
        var vm = new ProgrammerViewModel();
        vm.PressKeyCommand.Execute("1");
        vm.PressKeyCommand.Execute("0");

        Assert.Equal("10", vm.DecDisplay);
        Assert.Equal("A", vm.HexDisplay);
        Assert.Equal("12", vm.OctDisplay);
        Assert.Equal("1010", vm.BinDisplay);
    }

    [Fact]
    public void SetActiveBaseHex_EnablesHexDigitEntry()
    {
        var vm = new ProgrammerViewModel();
        vm.SetActiveBaseCommand.Execute("HEX");

        vm.PressKeyCommand.Execute("F");
        vm.PressKeyCommand.Execute("F");

        Assert.Equal("255", vm.DecDisplay);
        Assert.Equal("FF", vm.HexDisplay);
    }

    [Fact]
    public void AndOperation_AppliesAfterEquals()
    {
        var vm = new ProgrammerViewModel();
        vm.PressKeyCommand.Execute("1");
        vm.PressKeyCommand.Execute("2");
        vm.PressKeyCommand.Execute("AND");
        vm.PressKeyCommand.Execute("1");
        vm.PressKeyCommand.Execute("0");
        vm.PressKeyCommand.Execute("=");

        Assert.Equal("8", vm.DecDisplay);
    }

    [Fact]
    public void Not_FlipsBitsOfCurrentValue()
    {
        var vm = new ProgrammerViewModel();
        vm.PressKeyCommand.Execute("0");

        vm.PressKeyCommand.Execute("NOT");

        Assert.Equal("-1", vm.DecDisplay);
    }

    [Fact]
    public void ClearKey_ResetsToZero()
    {
        var vm = new ProgrammerViewModel();
        vm.PressKeyCommand.Execute("9");
        vm.PressKeyCommand.Execute("9");

        vm.PressKeyCommand.Execute("AC");

        Assert.Equal("0", vm.DecDisplay);
        Assert.Equal("0", vm.HexDisplay);
        Assert.Equal("0", vm.BinDisplay);
    }

    [Fact]
    public void BinaryActiveBase_RejectsDigitsAboveOne()
    {
        var vm = new ProgrammerViewModel();
        vm.SetActiveBaseCommand.Execute("BIN");

        vm.PressKeyCommand.Execute("1");
        vm.PressKeyCommand.Execute("2");

        Assert.Equal("1", vm.DecDisplay);
    }
}

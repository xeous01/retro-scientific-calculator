using ScientificCalculator.Mobile.Services;
using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile.Tests.ViewModels;

public sealed class ProgrammerViewModelTests
{
    [Fact]
    public void ConvertDecimalToHex_UpdatesResultAndRecentList()
    {
        var store = new FakeProgrammerConversionStore();
        var vm = new ProgrammerViewModel(store);

        vm.ValueText = "255";
        vm.FromBase = "DEC";
        vm.ToBase = "HEX";
        vm.ConvertCommand.Execute(null);

        Assert.Equal("FF HEX", vm.ResultText);
        Assert.Empty(vm.ErrorText);
        var recent = Assert.Single(vm.RecentConversions);
        Assert.Equal("255 DEC = FF HEX", recent.Label);
        Assert.Equal("255", store.Recent.Single().Value);
        Assert.Equal("FF", store.Recent.Single().Result);
    }

    [Theory]
    [InlineData("102", "BIN")]
    [InlineData("8", "OCT")]
    [InlineData("G", "HEX")]
    public void Convert_InvalidDigits_ShowsError(string value, string fromBase)
    {
        var vm = new ProgrammerViewModel(null, key => key);

        vm.ValueText = value;
        vm.FromBase = fromBase;
        vm.ToBase = "DEC";
        vm.ConvertCommand.Execute(null);

        Assert.Equal("Error_Programmer_Input", vm.ErrorText);
    }

    [Fact]
    public void PinCurrentPair_SavesFavoriteAndUsePairRestoresIt()
    {
        var store = new FakeProgrammerConversionStore();
        var vm = new ProgrammerViewModel(store);

        vm.FromBase = "BIN";
        vm.ToBase = "HEX";
        vm.PinCurrentPairCommand.Execute(null);

        var favorite = Assert.Single(vm.FavoritePairs);
        Assert.Equal("BIN -> HEX", favorite.Label);
        Assert.Equal("BIN", store.Favorites.Single().FromBase);
        Assert.Equal("HEX", store.Favorites.Single().ToBase);

        vm.FromBase = "DEC";
        vm.ToBase = "OCT";
        vm.UsePairCommand.Execute(favorite);

        Assert.Equal("BIN", vm.FromBase);
        Assert.Equal("HEX", vm.ToBase);
    }

    [Fact]
    public void DeleteFavorite_RemovesSavedPair()
    {
        var store = new FakeProgrammerConversionStore();
        var vm = new ProgrammerViewModel(store);
        vm.FromBase = "DEC";
        vm.ToBase = "HEX";
        vm.PinCurrentPairCommand.Execute(null);

        vm.DeleteFavoriteCommand.Execute(vm.FavoritePairs.Single());

        Assert.Empty(vm.FavoritePairs);
        Assert.Empty(store.Favorites);
    }

    private sealed class FakeProgrammerConversionStore : IProgrammerConversionStore
    {
        public List<ProgrammerBasePair> Favorites { get; private set; } = [];

        public List<ProgrammerConversionRecord> Recent { get; private set; } = [];

        public ProgrammerBasePair? LastPair { get; private set; }

        public IReadOnlyList<ProgrammerBasePair> LoadFavorites()
        {
            return Favorites;
        }

        public IReadOnlyList<ProgrammerConversionRecord> LoadRecent()
        {
            return Recent;
        }

        public ProgrammerBasePair? LoadLastPair()
        {
            return LastPair;
        }

        public void SaveFavorites(IReadOnlyList<ProgrammerBasePair> favorites)
        {
            Favorites = favorites.ToList();
        }

        public void SaveRecent(IReadOnlyList<ProgrammerConversionRecord> recent)
        {
            Recent = recent.ToList();
        }

        public void SaveLastPair(ProgrammerBasePair pair)
        {
            LastPair = pair;
        }
    }
}

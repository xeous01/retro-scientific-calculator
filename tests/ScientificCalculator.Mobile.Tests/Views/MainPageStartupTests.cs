namespace ScientificCalculator.Mobile.Tests.Views;

public sealed class MainPageStartupTests
{
    [Fact]
    public void ConstructorDoesNotStartHistoryLoadBeforeFirstRender()
    {
        var source = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml.cs"));
        var constructorBody = source[
            source.IndexOf("public MainPage()", StringComparison.Ordinal)..
            source.IndexOf("protected override void OnBindingContextChanged()", StringComparison.Ordinal)];

        Assert.DoesNotContain("LoadHistoryAsync", constructorBody, StringComparison.Ordinal);
        Assert.Contains("ScheduleDeferredHistoryLoad", source, StringComparison.Ordinal);
        Assert.Contains("protected override void OnAppearing()", source, StringComparison.Ordinal);
    }

    [Fact]
    public void ConstructorDoesNotCreateCoachmarkOverlayWhenItIsDismissed()
    {
        var source = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml.cs"));
        var constructorBody = source[
            source.IndexOf("public MainPage()", StringComparison.Ordinal)..
            source.IndexOf("protected override void OnAppearing()", StringComparison.Ordinal)];

        Assert.DoesNotContain("new CoachmarkOverlayView", constructorBody, StringComparison.Ordinal);
        Assert.Contains("EnsureCoachmarkOverlay", source, StringComparison.Ordinal);
        Assert.Contains("nameof(MainViewModel.IsCoachmarkVisible)", source, StringComparison.Ordinal);
    }

    [Fact]
    public void MiniHistoryLineBindingsUseCachedSplitLines()
    {
        var source = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/ViewModels/MainViewModel.cs"));

        Assert.Contains("partial void OnMiniHistoryPreviewChanged", source, StringComparison.Ordinal);
        Assert.DoesNotContain("public string MiniHistoryLine1\r\n    {\r\n        get\r\n        {\r\n            var lines = MiniHistoryPreview.Split", source, StringComparison.Ordinal);
        Assert.DoesNotContain("public string MiniHistoryLine2\r\n    {\r\n        get\r\n        {\r\n            var lines = MiniHistoryPreview.Split", source, StringComparison.Ordinal);
        Assert.DoesNotContain("public string MiniHistoryLine3\r\n    {\r\n        get\r\n        {\r\n            var lines = MiniHistoryPreview.Split", source, StringComparison.Ordinal);
    }

    [Fact]
    public void AppResourcesDoNotKeepUnusedLegacyButtonStyles()
    {
        var source = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/App.xaml"));
        var legacyStyleKeys = new[]
        {
            "ToolPageButtonStyle",
            "CalculatorKeyStyle",
            "NumberKeyStyle",
            "FunctionKeyStyle",
            "OperatorKeyStyle",
            "AccentKeyStyle"
        };

        foreach (var styleKey in legacyStyleKeys)
        {
            Assert.DoesNotContain($"x:Key=\"{styleKey}\"", source, StringComparison.Ordinal);
        }
    }

    private static string FindRepoFile(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"Could not find {relativePath} from {AppContext.BaseDirectory}.");
    }
}

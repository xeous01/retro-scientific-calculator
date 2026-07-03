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
        Assert.Contains("DeferredHistoryLoadDelay = TimeSpan.FromMilliseconds(1200)", source, StringComparison.Ordinal);
        Assert.Contains("ScheduleDeferredHistoryLoad", source, StringComparison.Ordinal);
        Assert.Contains("protected override void OnAppearing()", source, StringComparison.Ordinal);
    }

    [Fact]
    public void ConstructorDefersCoachmarkOverlayUntilAfterFirstRender()
    {
        var source = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml.cs"));
        var constructorBody = source[
            source.IndexOf("public MainPage()", StringComparison.Ordinal)..
            source.IndexOf("protected override void OnAppearing()", StringComparison.Ordinal)];

        Assert.DoesNotContain("new CoachmarkOverlayView", constructorBody, StringComparison.Ordinal);
        Assert.Contains("initiallyVisible: false", constructorBody, StringComparison.Ordinal);
        Assert.Contains("ScheduleDeferredCoachmark", source, StringComparison.Ordinal);
        Assert.Contains("DeferredCoachmarkDelay = TimeSpan.FromMilliseconds(2500)", source, StringComparison.Ordinal);
        Assert.Contains("EnsureCoachmarkOverlay", source, StringComparison.Ordinal);
        Assert.Contains("nameof(MainViewModel.IsCoachmarkVisible)", source, StringComparison.Ordinal);
    }

    [Fact]
    public void AppStartsMainPageWithoutShellRouter()
    {
        var appSource = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/App.xaml.cs"));
        var navigationSource = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/Services/ShellNavigationService.cs"));
        var mauiProgramSource = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/MauiProgram.cs"));
        var projectSource = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/ScientificCalculator.Mobile.csproj"));

        Assert.DoesNotContain("new AppShell()", appSource, StringComparison.Ordinal);
        Assert.Contains("new Window(mainPage)", appSource, StringComparison.Ordinal);
        Assert.Contains("PageNavigationService", navigationSource, StringComparison.Ordinal);
        Assert.Contains("Text = \"닫기\"", navigationSource, StringComparison.Ordinal);
        Assert.Contains("PopModalAsync", navigationSource, StringComparison.Ordinal);
        Assert.Contains("PushModalAsync(new NavigationPage(page))", navigationSource, StringComparison.Ordinal);
        Assert.Contains("AddSingleton<INavigationService, PageNavigationService>", mauiProgramSource, StringComparison.Ordinal);
        Assert.Contains("<Compile Remove=\"AppShell.xaml.cs\" />", projectSource, StringComparison.Ordinal);
        Assert.Contains("<MauiXaml Remove=\"AppShell.xaml\" />", projectSource, StringComparison.Ordinal);
    }

    [Fact]
    public void MainViewModelKeepsShareAndExportServicesLazyOnColdLaunch()
    {
        var source = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/MauiProgram.cs"));
        var factoryBody = source[
            source.IndexOf("AddTransient<MainViewModel>", StringComparison.Ordinal)..
            source.IndexOf("AddSingleton<IHapticSettings", StringComparison.Ordinal)];

        Assert.Contains("() => services.GetRequiredService<IMainPageDialogs>()", factoryBody, StringComparison.Ordinal);
        Assert.Contains("() => services.GetRequiredService<IClipboardService>()", factoryBody, StringComparison.Ordinal);
        Assert.Contains("() => services.GetRequiredService<IHistoryExportService>()", factoryBody, StringComparison.Ordinal);
        Assert.Contains("() => services.GetRequiredService<IShareService>()", factoryBody, StringComparison.Ordinal);
        var argumentLines = factoryBody
            .Split(["\r\n", "\n"], StringSplitOptions.None)
            .Select(line => line.Trim());
        Assert.DoesNotContain("services.GetRequiredService<IMainPageDialogs>(),", argumentLines);
        Assert.DoesNotContain("services.GetRequiredService<IHistoryExportService>(),", argumentLines);
    }

    [Fact]
    public void GraphPageExposesSharePngActionWithAccessibilityLabel()
    {
        var source = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/Pages/GraphPage.xaml"));

        Assert.Contains("AutomationId=\"Graph_SharePngButton\"", source, StringComparison.Ordinal);
        Assert.Contains("Text=\"{loc:Translate Graph_SharePng}\"", source, StringComparison.Ordinal);
        Assert.Contains("Command=\"{Binding SharePngCommand}\"", source, StringComparison.Ordinal);
        Assert.Contains("SemanticProperties.Description=\"{loc:Translate A11y_Graph_SharePng}\"", source, StringComparison.Ordinal);
    }

    [Fact]
    public void FirstPortraitBasicFrameDefersInactiveModePanels()
    {
        var source = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml.cs"));

        Assert.Contains("DetachDeferredPanelsForFirstPortraitFrame", source, StringComparison.Ordinal);
        Assert.Contains("CalculatorContent.Children.Remove(LandscapeBasicKeypadGrid)", source, StringComparison.Ordinal);
        Assert.Contains("CalculatorContent.Children.Remove(LandscapeScientificKeypadGrid)", source, StringComparison.Ordinal);
        Assert.Contains("CalculatorContent.Children.Remove(PortraitScientificPanel)", source, StringComparison.Ordinal);
        Assert.Contains("EnsureDeferredPanelsAttachedForCurrentMode", source, StringComparison.Ordinal);
        Assert.Contains("AttachDeferredPanel(LandscapeBasicKeypadGrid", source, StringComparison.Ordinal);
        Assert.Contains("AttachDeferredPanel(PortraitScientificPanel", source, StringComparison.Ordinal);
    }

    [Fact]
    public void LegacyAndroidSkipsDecorativeFirstDrawEffects()
    {
        var source = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml.cs"));
        var xaml = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));

        Assert.Contains("x:Name=\"ShellTextureGrid\"", xaml, StringComparison.Ordinal);
        Assert.Contains("ApplyLegacyAndroidFirstDrawTrim", source, StringComparison.Ordinal);
        Assert.Contains("CalculatorContentHost.Children.Remove(ShellTextureGrid)", source, StringComparison.Ordinal);
        Assert.Contains("LcdResultLabel.Shadow = null", source, StringComparison.Ordinal);
        Assert.Contains("OperatingSystem.IsAndroidVersionAtLeast(29)", source, StringComparison.Ordinal);
    }

    [Fact]
    public void StartupViewportAndLcdRefreshDoNotReapplyWholeLayoutAfterFirstFrame()
    {
        var source = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml.cs"));
        var onSizeAllocatedBody = source[
            source.IndexOf("protected override void OnSizeAllocated", StringComparison.Ordinal)..
            source.IndexOf("private void ApplyCalculatorContentRows()", StringComparison.Ordinal)];

        Assert.Contains("suppressViewportLayoutRefresh = true", source, StringComparison.Ordinal);
        Assert.Contains("if (suppressViewportLayoutRefresh)", source, StringComparison.Ordinal);
        Assert.Contains("lastAllocatedViewportHeight = height", onSizeAllocatedBody, StringComparison.Ordinal);
        Assert.Contains("ApplyCalculatorContentRows();", onSizeAllocatedBody, StringComparison.Ordinal);
        Assert.DoesNotContain("QueueLcdContentRefresh();", onSizeAllocatedBody, StringComparison.Ordinal);
        Assert.Contains("GetEstimatedPortraitContentHostHeight()", source, StringComparison.Ordinal);
        Assert.DoesNotContain("private void QueueLcdContentRefresh()", source, StringComparison.Ordinal);
        Assert.DoesNotContain("Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(240)", source, StringComparison.Ordinal);
    }

    [Fact]
    public void CalculatorShellDoesNotDelayFirstVisibleFrameBehindBlankScreen()
    {
        var source = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml.cs"));
        var xaml = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));

        Assert.Contains("x:Name=\"CalculatorShell\"", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("Opacity=\"0\"", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("QueueFirstStableCalculatorFrameReveal", source, StringComparison.Ordinal);
        Assert.DoesNotContain("ShowFirstStableCalculatorFrame", source, StringComparison.Ordinal);
        Assert.DoesNotContain("CalculatorShell.Opacity = 1;", source, StringComparison.Ordinal);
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

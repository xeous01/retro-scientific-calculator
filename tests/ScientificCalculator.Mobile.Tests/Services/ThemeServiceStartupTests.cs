namespace ScientificCalculator.Mobile.Tests.Services;

public sealed class ThemeServiceStartupTests
{
    [Fact]
    public void ConstructorUsesStartupThemePathInsteadOfFullApplyTheme()
    {
        var source = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/Services/ThemeService.cs"));

        Assert.Contains("EnsureThemeApplied(CurrentTheme)", source, StringComparison.Ordinal);
        Assert.DoesNotContain("ApplyTheme(CurrentTheme)", source, StringComparison.Ordinal);
    }

    [Fact]
    public void ThemeReplacementSkipsWhenRequestedThemeIsAlreadyMerged()
    {
        var source = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/Services/ThemeService.cs"));

        Assert.Contains("HasThemeDictionary(resources, theme)", source, StringComparison.Ordinal);
        Assert.Contains("return;", source, StringComparison.Ordinal);
        Assert.Contains("ThemeDictionaryNameKey", source, StringComparison.Ordinal);
    }

    [Fact]
    public void UserThemeSelectionForcesDictionaryReplacementEvenWhenThemeIsAlreadyMerged()
    {
        var source = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/Services/ThemeService.cs"));

        Assert.Contains("EnsureThemeApplied(theme, forceReplace: true)", source, StringComparison.Ordinal);
        Assert.Contains("if (!forceReplace && HasThemeDictionary(resources, theme))", source, StringComparison.Ordinal);
    }

    [Fact]
    public void ThemeReplacementPublishesResourcesToRefreshDynamicBindings()
    {
        var source = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/Services/ThemeService.cs"));

        Assert.Contains("var themeDictionary = CreateThemeDictionary(theme)", source, StringComparison.Ordinal);
        Assert.Contains("resources.MergedDictionaries.Add(themeDictionary)", source, StringComparison.Ordinal);
        Assert.Contains("PublishThemeResources(resources, themeDictionary)", source, StringComparison.Ordinal);
        Assert.Contains("resources[key] = themeDictionary[key]", source, StringComparison.Ordinal);
        Assert.Contains("ThemeDictionaryNameKey", source, StringComparison.Ordinal);
    }

    [Fact]
    public void StartupAndThemeChangesRefreshPlatformSystemBars()
    {
        var source = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/Services/ThemeService.cs"));

        Assert.Contains("ApplyPlatformSystemBars(CurrentTheme)", source, StringComparison.Ordinal);
        Assert.Contains("ApplyPlatformSystemBars(theme)", source, StringComparison.Ordinal);
    }

    [Fact]
    public void AndroidSystemBarsUseThemeBackgroundInsteadOfHardCodedBlack()
    {
        var source = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/Platforms/Android/ThemeService.Android.cs"));
        var activity = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/Platforms/Android/MainActivity.cs"));

        Assert.Contains("UseBlackSystemBackgroundForLayoutQa", source, StringComparison.Ordinal);
        Assert.Contains("\"PageBackground\"", source, StringComparison.Ordinal);
        Assert.Contains("SetNavigationBarColor(androidColor)", source, StringComparison.Ordinal);
        Assert.Contains("NavigationBarContrastEnforced = false", source, StringComparison.Ordinal);
        Assert.DoesNotContain("SetNavigationBarColor(Android.Graphics.Color.Black)", activity, StringComparison.Ordinal);
    }

    [Fact]
    public void RemovedThemesAreNotPackagedOrReferenced()
    {
        var themeService = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/Services/ThemeService.cs"));
        var themeContract = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/Services/IThemeService.cs"));
        var androidThemeService = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/Platforms/Android/ThemeService.Android.cs"));

        Assert.DoesNotContain("SolarLight", themeService, StringComparison.Ordinal);
        Assert.DoesNotContain("Sepia", themeService, StringComparison.Ordinal);
        Assert.DoesNotContain("SolarLight", themeContract, StringComparison.Ordinal);
        Assert.DoesNotContain("Sepia", themeContract, StringComparison.Ordinal);
        Assert.DoesNotContain("SolarLight", androidThemeService, StringComparison.Ordinal);
        Assert.DoesNotContain("Sepia", androidThemeService, StringComparison.Ordinal);
        AssertRepoFileMissing("src/ScientificCalculator.Mobile/Resources/Themes/SolarLight.xaml");
        AssertRepoFileMissing("src/ScientificCalculator.Mobile/Resources/Themes/SolarLight.xaml.cs");
        AssertRepoFileMissing("src/ScientificCalculator.Mobile/Resources/Themes/Sepia.xaml");
        AssertRepoFileMissing("src/ScientificCalculator.Mobile/Resources/Themes/Sepia.xaml.cs");
    }

    [Fact]
    public void SettingsPageExposesProControlsWhileFreePolicyStillLimitsThemes()
    {
        var themeService = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/Services/ThemeService.cs"));
        var appEdition = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/Services/AppEdition.cs"));
        var settingsPage = File.ReadAllText(FindRepoFile("src/ScientificCalculator.Mobile/Pages/SettingsPage.xaml"));

        Assert.Contains("public IReadOnlyList<CalculatorTheme> Themes => AppEdition.SupportedThemes;", themeService, StringComparison.Ordinal);
        Assert.Contains("public const bool IsPro = false;", appEdition, StringComparison.Ordinal);
        Assert.Contains("CalculatorTheme.ClassicGreen", appEdition, StringComparison.Ordinal);
        Assert.Contains("NormalizeSupportedTheme", themeService, StringComparison.Ordinal);
        Assert.Contains("Settings_ThemePicker", settingsPage, StringComparison.Ordinal);
        Assert.Contains("Settings_HapticIntensitySlider", settingsPage, StringComparison.Ordinal);
        Assert.Contains("Settings_SoundVolumeSlider", settingsPage, StringComparison.Ordinal);
        Assert.Contains("Settings_ProRoadmapButton", settingsPage, StringComparison.Ordinal);
        Assert.Contains("Settings_UnitsButton", settingsPage, StringComparison.Ordinal);
        Assert.Contains("Settings_CurrencyButton", settingsPage, StringComparison.Ordinal);
        Assert.Contains("Settings_StatsButton", settingsPage, StringComparison.Ordinal);
        Assert.Contains("Settings_GraphButton", settingsPage, StringComparison.Ordinal);
        Assert.Contains("Settings_ProgrammerButton", settingsPage, StringComparison.Ordinal);
        Assert.Contains("IsVisible=\"{Binding IsPro}\"", settingsPage, StringComparison.Ordinal);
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

    private static void AssertRepoFileMissing(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var repoRoot = Path.Combine(directory.FullName, "src", "ScientificCalculator.Mobile");
            if (Directory.Exists(repoRoot))
            {
                Assert.False(File.Exists(Path.Combine(directory.FullName, relativePath)), relativePath);
                return;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException($"Could not find repo root from {AppContext.BaseDirectory}.");
    }
}

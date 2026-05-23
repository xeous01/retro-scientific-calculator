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

using ScientificCalculator.Mobile.Services;

namespace ScientificCalculator.Mobile.Tests.Services;

public sealed class AppEditionTests
{
    [Fact]
    public void DefaultTestBuildKeepsFreeEditionPolicy()
    {
        Assert.False(AppEdition.IsPro);
        Assert.Equal(0, AppEdition.DefaultHapticIntensity);
        Assert.Equal(0, AppEdition.DefaultSoundVolume);
        Assert.Equal([CalculatorTheme.ClassicGreen], AppEdition.SupportedThemes);
        Assert.DoesNotContain("Settings_Programmer", AppEdition.ToolOptionKeys);
    }

    [Fact]
    public void MobileProjectDefinesSeparateProReleaseIdentity()
    {
        var root = FindRepositoryRoot();
        var project = File.ReadAllText(Path.Combine(
            root,
            "src",
            "ScientificCalculator.Mobile",
            "ScientificCalculator.Mobile.csproj"));

        Assert.Contains("RetroSciCalcEdition", project, StringComparison.Ordinal);
        Assert.Contains("RETROSCICALC_PRO", project, StringComparison.Ordinal);
        Assert.Contains("com.silverbell.retroscicalc.pro", project, StringComparison.Ordinal);
        Assert.Contains("레트로 공학용 계산기 Pro", project, StringComparison.Ordinal);
        Assert.Contains("Resources\\Raw\\sound_*.wav\" Condition=\"'$(RetroSciCalcEdition)' != 'Pro'", project, StringComparison.Ordinal);
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "ScientificCalculator.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Repository root containing ScientificCalculator.sln was not found.");
    }
}

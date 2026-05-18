namespace ScientificCalculator.Mobile.Tests;

public sealed class BrandSanitizationTests
{
    [Fact]
    public void UserFacingReleaseTextDoesNotContainThirdPartyCalculatorBrands()
    {
        var files = FindRepoFiles(
            "src/ScientificCalculator.Mobile/Resources/Strings/AppResources.resx",
            "src/ScientificCalculator.Mobile/Resources/Strings/AppResources.ko.resx",
            "docs/play-store/listing-en.md",
            "docs/play-store/listing-ko.md",
            "src/ScientificCalculator.Mobile/Services/IThemeService.cs");

        foreach (var file in files)
        {
            var text = File.ReadAllText(file);
            Assert.DoesNotContain("Casio", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Sharp", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("카시오", text, StringComparison.OrdinalIgnoreCase);
        }
    }

    private static IEnumerable<string> FindRepoFiles(params string[] relativePaths)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (relativePaths.All(path => File.Exists(Path.Combine(directory.FullName, path))))
            {
                return relativePaths.Select(path => Path.Combine(directory.FullName, path));
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"Could not find repo files from {AppContext.BaseDirectory}.");
    }
}

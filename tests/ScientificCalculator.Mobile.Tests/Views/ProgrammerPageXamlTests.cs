using System.Xml.Linq;

namespace ScientificCalculator.Mobile.Tests.Views;

public sealed class ProgrammerPageXamlTests
{
    [Fact]
    public void ProgrammerPageUsesConverterControlsAndNoBitwiseKeypad()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/Pages/ProgrammerPage.xaml"));
        var text = document.ToString(SaveOptions.DisableFormatting);

        Assert.Contains("Programmer_ValueEntry", text);
        Assert.Contains("Programmer_FromPicker", text);
        Assert.Contains("Programmer_ToPicker", text);
        Assert.Contains("Programmer_ConvertButton", text);
        Assert.Contains("Programmer_Result", text);
        Assert.Contains("Programmer_FavoritesList", text);
        Assert.Contains("Programmer_RecentList", text);

        Assert.DoesNotContain("Programmer_And", text);
        Assert.DoesNotContain("Programmer_Or", text);
        Assert.DoesNotContain("Programmer_Xor", text);
        Assert.DoesNotContain("Programmer_Not", text);
        Assert.DoesNotContain("Programmer_Shl", text);
        Assert.DoesNotContain("Programmer_Shr", text);
        Assert.DoesNotContain("ProgrammerNumberGrid", text);
        Assert.DoesNotContain("ProgrammerHexGrid", text);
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

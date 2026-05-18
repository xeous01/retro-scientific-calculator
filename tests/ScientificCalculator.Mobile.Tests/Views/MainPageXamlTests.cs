using System.Xml.Linq;

namespace ScientificCalculator.Mobile.Tests.Views;

public sealed class MainPageXamlTests
{
    [Fact]
    public void HistoryInlineActionButtonsHaveLargeTouchTargets()
    {
        var document = XDocument.Load(FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml"));
        var buttons = document.Descendants()
            .Where(element => element.Name.LocalName == "Button")
            .ToList();

        var editButton = FindButton(buttons, "History_EditNoteButton");
        var deleteButton = FindButton(buttons, "History_DeleteButton");

        AssertLargeTouchTarget(editButton);
        AssertLargeTouchTarget(deleteButton);
    }

    private static XElement FindButton(IEnumerable<XElement> buttons, string automationId)
    {
        var button = buttons.SingleOrDefault(element =>
            element.Attributes().Any(attribute =>
                attribute.Name.LocalName == "AutomationId" &&
                attribute.Value == automationId));

        Assert.NotNull(button);
        return button;
    }

    private static void AssertLargeTouchTarget(XElement button)
    {
        Assert.True(
            GetDoubleAttribute(button, "MinimumWidthRequest") >= 64,
            $"{GetAutomationId(button)} should have at least 64dp touch width.");
        Assert.True(
            GetDoubleAttribute(button, "MinimumHeightRequest") >= 64,
            $"{GetAutomationId(button)} should have at least 64dp touch height.");
    }

    private static double GetDoubleAttribute(XElement element, string name)
    {
        var value = element.Attributes()
            .Single(attribute => attribute.Name.LocalName == name)
            .Value;

        return double.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
    }

    private static string GetAutomationId(XElement element) =>
        element.Attributes().Single(attribute => attribute.Name.LocalName == "AutomationId").Value;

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

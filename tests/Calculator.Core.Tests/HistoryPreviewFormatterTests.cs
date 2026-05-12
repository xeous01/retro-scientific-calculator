using Calculator.Core;

namespace Calculator.Core.Tests;

public sealed class HistoryPreviewFormatterTests
{
    [Fact]
    public void BuildMiniPreview_UsesRecentEntriesUntilFiveLinesAreFilled()
    {
        var entries = new[]
        {
            new StandardHistoryEntry("1 + 2", "3"),
            new StandardHistoryEntry("4 + 5", "9"),
            new StandardHistoryEntry("6 + 7", "13"),
            new StandardHistoryEntry("8 + 9", "17"),
            new StandardHistoryEntry("10 + 11", "21"),
            new StandardHistoryEntry("12 + 13", "25")
        };

        var preview = HistoryPreviewFormatter.BuildMiniPreview(entries, maxLines: 5, maxCharactersPerLine: 40);

        Assert.Equal(
            new[]
            {
                "1 + 2 = 3",
                "4 + 5 = 9",
                "6 + 7 = 13",
                "8 + 9 = 17",
                "10 + 11 = 21"
            },
            preview);
    }

    [Fact]
    public void BuildMiniPreview_DropsWholeEntryWhenWrappedEntryWouldExceedFiveLines()
    {
        var entries = new[]
        {
            new StandardHistoryEntry("1234567890 + 1234567890", "2469135780"),
            new StandardHistoryEntry("2222222222 + 2222222222", "4444444444"),
            new StandardHistoryEntry("3 + 3", "6")
        };

        var preview = HistoryPreviewFormatter.BuildMiniPreview(entries, maxLines: 5, maxCharactersPerLine: 12);

        Assert.Equal(
            new[]
            {
                "1234567890 +",
                "1234567890 =",
                "2469135780"
            },
            preview);
    }

    [Fact]
    public void BuildMiniPreview_LeavesLaterEntriesOutWhenNewestEntryUsesAllFiveLines()
    {
        var entries = new[]
        {
            new StandardHistoryEntry("1111111111 + 2222222222 + 3333333333 + 4444444444", "11111111110"),
            new StandardHistoryEntry("1 + 1", "2")
        };

        var preview = HistoryPreviewFormatter.BuildMiniPreview(entries, maxLines: 5, maxCharactersPerLine: 12);

        Assert.Equal(
            new[]
            {
                "1111111111 +",
                "2222222222 +",
                "3333333333 +",
                "4444444444 =",
                "11111111110"
            },
            preview);
    }
}

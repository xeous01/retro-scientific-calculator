using Calculator.Core;

namespace Calculator.Core.Tests;

public sealed class HistoryPreviewFormatterTests
{
    [Fact]
    public void BuildMiniPreview_DisplaysNewestSelectedEntryLast()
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
                "10 + 11 = 21",
                "8 + 9 = 17",
                "6 + 7 = 13",
                "4 + 5 = 9",
                "1 + 2 = 3"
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
    public void BuildMiniPreview_UsesMostRecentEntriesBeforeReversingDisplayOrder()
    {
        var entries = new[]
        {
            new StandardHistoryEntry("newest", "3"),
            new StandardHistoryEntry("middle", "2"),
            new StandardHistoryEntry("oldest selected", "1"),
            new StandardHistoryEntry("too old", "0")
        };

        var preview = HistoryPreviewFormatter.BuildMiniPreview(entries, maxLines: 3, maxCharactersPerLine: 40);

        Assert.Equal(
            new[]
            {
                "oldest selected = 1",
                "middle = 2",
                "newest = 3"
            },
            preview);
    }

    [Fact]
    public void BuildMiniPreview_LeavesMemoryEventsOut()
    {
        var entries = new[]
        {
            new StandardHistoryEntry("M+ 12", "12", Kind: StandardHistoryEntryKind.Memory),
            new StandardHistoryEntry("2 + 2", "4"),
            new StandardHistoryEntry("MR", "12", Kind: StandardHistoryEntryKind.Memory),
            new StandardHistoryEntry("1 + 1", "2")
        };

        var preview = HistoryPreviewFormatter.BuildMiniPreview(entries, maxLines: 3, maxCharactersPerLine: 40);

        Assert.Equal(
            new[]
            {
                "1 + 1 = 2",
                "2 + 2 = 4"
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

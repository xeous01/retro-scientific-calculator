namespace Calculator.Core;

public static class HistoryPreviewFormatter
{
    public static IReadOnlyList<string> BuildMiniPreview(
        IEnumerable<StandardHistoryEntry> entries,
        int maxLines,
        int maxCharactersPerLine)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxLines);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxCharactersPerLine);

        var selectedEntries = new List<IReadOnlyList<string>>(maxLines);
        var selectedLineCount = 0;
        foreach (var entry in entries.Where(static entry => entry.Kind == StandardHistoryEntryKind.Calculation))
        {
            var wrappedEntry = Wrap($"{entry.Expression} = {entry.Result}", maxCharactersPerLine);
            if (wrappedEntry.Count > maxLines)
            {
                wrappedEntry = wrappedEntry.Take(maxLines).ToList();
            }

            if (selectedLineCount + wrappedEntry.Count > maxLines)
            {
                break;
            }

            selectedEntries.Add(wrappedEntry);
            selectedLineCount += wrappedEntry.Count;
        }

        selectedEntries.Reverse();
        return selectedEntries.SelectMany(static lines => lines).ToList();
    }

    private static List<string> Wrap(string text, int maxCharactersPerLine)
    {
        var lines = new List<string>();
        var remaining = text.Trim();
        while (remaining.Length > maxCharactersPerLine)
        {
            var breakAt = remaining.LastIndexOf(' ', maxCharactersPerLine);
            if (breakAt <= 0)
            {
                breakAt = maxCharactersPerLine;
            }

            lines.Add(remaining[..breakAt].TrimEnd());
            remaining = remaining[breakAt..].TrimStart();
        }

        if (remaining.Length > 0)
        {
            lines.Add(remaining);
        }

        return lines;
    }
}

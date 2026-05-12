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

        var preview = new List<string>(maxLines);
        foreach (var entry in entries)
        {
            var wrappedEntry = Wrap($"{entry.Expression} = {entry.Result}", maxCharactersPerLine);
            if (wrappedEntry.Count > maxLines)
            {
                wrappedEntry = wrappedEntry.Take(maxLines).ToList();
            }

            if (preview.Count + wrappedEntry.Count > maxLines)
            {
                break;
            }

            preview.AddRange(wrappedEntry);
        }

        return preview;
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

namespace Calculator.Core;

public sealed class HistoryStore
{
    private readonly List<HistoryEntry> entries = [];

    public HistoryStore(int capacity = 25)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be positive.");
        }

        Capacity = capacity;
    }

    public int Capacity { get; }

    public IReadOnlyList<HistoryEntry> Entries => entries;

    public void Add(string expression, double result)
    {
        entries.Insert(0, new HistoryEntry(expression, result, DateTimeOffset.Now));

        if (entries.Count > Capacity)
        {
            entries.RemoveRange(Capacity, entries.Count - Capacity);
        }
    }

    public void Clear()
    {
        entries.Clear();
    }
}

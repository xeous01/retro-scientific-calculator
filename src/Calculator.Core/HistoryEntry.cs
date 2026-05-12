namespace Calculator.Core;

public sealed record HistoryEntry(string Expression, double Result, DateTimeOffset CreatedAt);

using System.Text.Json.Serialization;

namespace Calculator.Core;

public enum StandardHistoryEntryKind
{
    Calculation = 0,
    Memory = 1
}

public sealed record StandardHistoryEntry(
    string Expression,
    string Result,
    DateTimeOffset CreatedAt = default,
    string Note = "",
    StandardHistoryEntryKind Kind = StandardHistoryEntryKind.Calculation)
{
    [JsonIgnore]
    public string Display => $"{Expression} = {Result}";

    [JsonIgnore]
    public string CreatedAtDisplay => CreatedAt == default
        ? string.Empty
        : CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");

    [JsonIgnore]
    public bool HasNote => !string.IsNullOrWhiteSpace(Note);
}

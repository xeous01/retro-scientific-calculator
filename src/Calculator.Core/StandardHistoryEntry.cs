using System.Text.Json.Serialization;

namespace Calculator.Core;

public sealed record StandardHistoryEntry(
    string Expression,
    string Result,
    DateTimeOffset CreatedAt = default,
    string Note = "")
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

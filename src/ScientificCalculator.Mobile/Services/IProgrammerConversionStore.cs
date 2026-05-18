namespace ScientificCalculator.Mobile.Services;

public sealed record ProgrammerBasePair(string FromBase, string ToBase);

public sealed record ProgrammerConversionRecord(string FromBase, string ToBase, string Value, string Result);

public interface IProgrammerConversionStore
{
    IReadOnlyList<ProgrammerBasePair> LoadFavorites();

    IReadOnlyList<ProgrammerConversionRecord> LoadRecent();

    ProgrammerBasePair? LoadLastPair();

    void SaveFavorites(IReadOnlyList<ProgrammerBasePair> favorites);

    void SaveRecent(IReadOnlyList<ProgrammerConversionRecord> recent);

    void SaveLastPair(ProgrammerBasePair pair);
}

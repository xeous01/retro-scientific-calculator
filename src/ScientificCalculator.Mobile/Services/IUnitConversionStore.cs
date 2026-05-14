using Calculator.Core;

namespace ScientificCalculator.Mobile.Services;

public sealed record UnitPair(UnitCategory Category, string FromUnit, string ToUnit);

public sealed record UnitConversionRecord(UnitCategory Category, string FromUnit, string ToUnit, string Value, string Result);

public interface IUnitConversionStore
{
    IReadOnlyList<UnitPair> LoadFavorites();

    IReadOnlyList<UnitConversionRecord> LoadRecent();

    UnitPair? LoadLastPair(UnitCategory category);

    void SaveFavorites(IReadOnlyList<UnitPair> favorites);

    void SaveRecent(IReadOnlyList<UnitConversionRecord> recent);

    void SaveLastPair(UnitPair pair);
}

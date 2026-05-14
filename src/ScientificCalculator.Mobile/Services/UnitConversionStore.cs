using System.Text.Json;
using Calculator.Core;
using Microsoft.Maui.Storage;

namespace ScientificCalculator.Mobile.Services;

public sealed class UnitConversionStore : IUnitConversionStore
{
    private const string FavoritesKey = "unit_converter_favorites_v1";
    private const string RecentKey = "unit_converter_recent_v1";
    private const string LastPairsKey = "unit_converter_last_pairs_v1";

    public IReadOnlyList<UnitPair> LoadFavorites()
    {
        return Read<List<UnitPair>>(FavoritesKey) ?? [];
    }

    public IReadOnlyList<UnitConversionRecord> LoadRecent()
    {
        return Read<List<UnitConversionRecord>>(RecentKey) ?? [];
    }

    public UnitPair? LoadLastPair(UnitCategory category)
    {
        var pairs = Read<Dictionary<UnitCategory, UnitPair>>(LastPairsKey);
        return pairs is not null && pairs.TryGetValue(category, out var pair) ? pair : null;
    }

    public void SaveFavorites(IReadOnlyList<UnitPair> favorites)
    {
        Write(FavoritesKey, favorites.Take(5).ToList());
    }

    public void SaveRecent(IReadOnlyList<UnitConversionRecord> recent)
    {
        Write(RecentKey, recent.Take(5).ToList());
    }

    public void SaveLastPair(UnitPair pair)
    {
        var pairs = Read<Dictionary<UnitCategory, UnitPair>>(LastPairsKey) ?? [];
        pairs[pair.Category] = pair;
        Write(LastPairsKey, pairs);
    }

    private static T? Read<T>(string key)
    {
        var json = Preferences.Default.Get(key, string.Empty);
        return string.IsNullOrWhiteSpace(json) ? default : JsonSerializer.Deserialize<T>(json);
    }

    private static void Write<T>(string key, T value)
    {
        Preferences.Default.Set(key, JsonSerializer.Serialize(value));
    }
}

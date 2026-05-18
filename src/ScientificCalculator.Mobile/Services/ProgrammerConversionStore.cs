using System.Text.Json;
using Microsoft.Maui.Storage;

namespace ScientificCalculator.Mobile.Services;

public sealed class ProgrammerConversionStore : IProgrammerConversionStore
{
    private const string FavoritesKey = "programmer_converter_favorites_v1";
    private const string RecentKey = "programmer_converter_recent_v1";
    private const string LastPairKey = "programmer_converter_last_pair_v1";

    public IReadOnlyList<ProgrammerBasePair> LoadFavorites()
    {
        return Read<List<ProgrammerBasePair>>(FavoritesKey) ?? [];
    }

    public IReadOnlyList<ProgrammerConversionRecord> LoadRecent()
    {
        return Read<List<ProgrammerConversionRecord>>(RecentKey) ?? [];
    }

    public ProgrammerBasePair? LoadLastPair()
    {
        return Read<ProgrammerBasePair>(LastPairKey);
    }

    public void SaveFavorites(IReadOnlyList<ProgrammerBasePair> favorites)
    {
        Write(FavoritesKey, favorites.Take(5).ToList());
    }

    public void SaveRecent(IReadOnlyList<ProgrammerConversionRecord> recent)
    {
        Write(RecentKey, recent.Take(5).ToList());
    }

    public void SaveLastPair(ProgrammerBasePair pair)
    {
        Write(LastPairKey, pair);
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

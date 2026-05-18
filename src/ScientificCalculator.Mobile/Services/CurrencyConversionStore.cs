using System.Text.Json;
using Microsoft.Maui.Storage;

namespace ScientificCalculator.Mobile.Services;

public sealed class CurrencyConversionStore : ICurrencyConversionStore
{
    private const string FavoritesKey = "currency_converter_favorites_v1";
    private const string RecentKey = "currency_converter_recent_v1";
    private const string CachedRatesKey = "currency_converter_cached_rates_v1";

    public IReadOnlyList<CurrencyPair> LoadFavorites()
    {
        return Read<List<CurrencyPair>>(FavoritesKey) ?? [];
    }

    public IReadOnlyList<CurrencyConversionRecord> LoadRecent()
    {
        return Read<List<CurrencyConversionRecord>>(RecentKey) ?? [];
    }

    public CurrencyRateSnapshot? LoadCachedRate(string fromCurrency, string toCurrency)
    {
        var rates = Read<Dictionary<string, CurrencyRateSnapshot>>(CachedRatesKey);
        return rates is not null && rates.TryGetValue(GetKey(fromCurrency, toCurrency), out var snapshot)
            ? snapshot
            : null;
    }

    public void SaveFavorites(IReadOnlyList<CurrencyPair> favorites)
    {
        Write(FavoritesKey, favorites.Take(5).ToList());
    }

    public void SaveRecent(IReadOnlyList<CurrencyConversionRecord> recent)
    {
        Write(RecentKey, recent.Take(5).ToList());
    }

    public void SaveCachedRate(CurrencyRateSnapshot snapshot)
    {
        var rates = Read<Dictionary<string, CurrencyRateSnapshot>>(CachedRatesKey) ?? [];
        rates[GetKey(snapshot.FromCurrency, snapshot.ToCurrency)] = snapshot;
        Write(CachedRatesKey, rates);
    }

    private static string GetKey(string fromCurrency, string toCurrency)
    {
        return $"{fromCurrency.ToUpperInvariant()}:{toCurrency.ToUpperInvariant()}";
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

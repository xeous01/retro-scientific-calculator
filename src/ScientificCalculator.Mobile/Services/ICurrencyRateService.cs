namespace ScientificCalculator.Mobile.Services;

public sealed record CurrencyPair(string FromCurrency, string ToCurrency);

public sealed record CurrencyConversionRecord(string FromCurrency, string ToCurrency, string Amount, string Result, decimal Rate, DateTimeOffset FetchedAt);

public sealed record CurrencyRateSnapshot(string FromCurrency, string ToCurrency, decimal Rate, DateTimeOffset FetchedAt);

public interface ICurrencyRateService
{
    Task<CurrencyRateSnapshot> GetLatestRateAsync(string fromCurrency, string toCurrency, CancellationToken cancellationToken = default);
}

public interface ICurrencyConversionStore
{
    IReadOnlyList<CurrencyPair> LoadFavorites();

    IReadOnlyList<CurrencyConversionRecord> LoadRecent();

    CurrencyRateSnapshot? LoadCachedRate(string fromCurrency, string toCurrency);

    void SaveFavorites(IReadOnlyList<CurrencyPair> favorites);

    void SaveRecent(IReadOnlyList<CurrencyConversionRecord> recent);

    void SaveCachedRate(CurrencyRateSnapshot snapshot);
}

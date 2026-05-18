using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace ScientificCalculator.Mobile.Services;

public sealed class FrankfurterCurrencyRateService(HttpClient httpClient) : ICurrencyRateService
{
    private const string BaseUrl = "https://api.frankfurter.dev/v2/rates";

    public async Task<CurrencyRateSnapshot> GetLatestRateAsync(string fromCurrency, string toCurrency, CancellationToken cancellationToken = default)
    {
        fromCurrency = fromCurrency.ToUpperInvariant();
        toCurrency = toCurrency.ToUpperInvariant();
        if (fromCurrency == toCurrency)
        {
            return new CurrencyRateSnapshot(fromCurrency, toCurrency, 1m, DateTimeOffset.Now);
        }

        var url = string.Create(
            CultureInfo.InvariantCulture,
            $"{BaseUrl}?base={Uri.EscapeDataString(fromCurrency)}&quotes={Uri.EscapeDataString(toCurrency)}");
        var rates = await httpClient.GetFromJsonAsync<List<FrankfurterRate>>(url, cancellationToken);
        var rate = rates?.FirstOrDefault(rate => string.Equals(rate.Quote, toCurrency, StringComparison.OrdinalIgnoreCase));
        if (rate is null)
        {
            throw new InvalidOperationException("Currency rate was not returned by the rate provider.");
        }

        var fetchedAt = DateTimeOffset.TryParse(rate.Date, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsedDate)
            ? parsedDate
            : DateTimeOffset.Now;
        return new CurrencyRateSnapshot(rate.Base.ToUpperInvariant(), rate.Quote.ToUpperInvariant(), rate.Rate, fetchedAt);
    }

    private sealed record FrankfurterRate(
        [property: JsonPropertyName("date")] string Date,
        [property: JsonPropertyName("base")] string Base,
        [property: JsonPropertyName("quote")] string Quote,
        [property: JsonPropertyName("rate")] decimal Rate);
}

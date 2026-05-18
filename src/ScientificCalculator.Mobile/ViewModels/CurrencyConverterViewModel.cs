using System.Collections.ObjectModel;
using System.Globalization;
using Calculator.Core;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ScientificCalculator.Mobile.Services;

namespace ScientificCalculator.Mobile.ViewModels;

public sealed record CurrencyOption(string Code, string Name);

public sealed record CurrencyPairItem(string FromCurrency, string ToCurrency, string Label, string? Amount = null, string? Result = null);

public sealed partial class CurrencyConverterViewModel : ObservableObject
{
    private static readonly CurrencyOption[] DefaultCurrencies =
    [
        new("USD", "US Dollar"),
        new("KRW", "Korean Won"),
        new("EUR", "Euro"),
        new("JPY", "Japanese Yen"),
        new("CNY", "Chinese Yuan"),
        new("GBP", "British Pound"),
        new("AUD", "Australian Dollar"),
        new("CAD", "Canadian Dollar")
    ];

    private readonly ICurrencyRateService rateService;
    private readonly ICurrencyConversionStore? store;
    private readonly Func<string, string> localize;

    public CurrencyConverterViewModel(ICurrencyRateService rateService, ICurrencyConversionStore? store = null, Func<string, string>? localize = null)
    {
        this.rateService = rateService;
        this.store = store;
        this.localize = localize ?? (key => key);

        foreach (var currency in DefaultCurrencies)
        {
            CurrencyOptions.Add(currency);
        }

        foreach (var favorite in store?.LoadFavorites() ?? [])
        {
            FavoritePairs.Add(ToPairItem(favorite));
        }

        foreach (var recent in store?.LoadRecent() ?? [])
        {
            RecentConversions.Add(ToPairItem(new CurrencyPair(recent.FromCurrency, recent.ToCurrency), recent.Amount, recent.Result));
        }

        FromCurrencyOption = CurrencyOptions.First(option => option.Code == "USD");
        ToCurrencyOption = CurrencyOptions.First(option => option.Code == "KRW");
        AmountText = "1";
        ResultText = "0";
        RateInfoText = this.localize("Currency_Rate_NotLoaded");
    }

    public ObservableCollection<CurrencyOption> CurrencyOptions { get; } = [];

    public ObservableCollection<CurrencyPairItem> FavoritePairs { get; } = [];

    public ObservableCollection<CurrencyPairItem> RecentConversions { get; } = [];

    public string? FromCurrency
    {
        get => FromCurrencyOption?.Code;
        set
        {
            if (value is not null)
            {
                FromCurrencyOption = CurrencyOptions.FirstOrDefault(option => string.Equals(option.Code, value, StringComparison.OrdinalIgnoreCase));
            }
        }
    }

    public string? ToCurrency
    {
        get => ToCurrencyOption?.Code;
        set
        {
            if (value is not null)
            {
                ToCurrencyOption = CurrencyOptions.FirstOrDefault(option => string.Equals(option.Code, value, StringComparison.OrdinalIgnoreCase));
            }
        }
    }

    [ObservableProperty]
    private CurrencyOption? fromCurrencyOption;

    [ObservableProperty]
    private CurrencyOption? toCurrencyOption;

    [ObservableProperty]
    private string amountText = "1";

    [ObservableProperty]
    private string resultText = "0";

    [ObservableProperty]
    private string rateInfoText = string.Empty;

    [ObservableProperty]
    private string errorText = string.Empty;

    [RelayCommand]
    private async Task ConvertAsync()
    {
        ErrorText = string.Empty;
        if (FromCurrencyOption is null
            || ToCurrencyOption is null
            || !decimal.TryParse(AmountText, NumberStyles.Float, CultureInfo.InvariantCulture, out var amount))
        {
            ErrorText = localize("Error_Currency_Input");
            return;
        }

        CurrencyRateSnapshot snapshot;
        var usedCache = false;
        try
        {
            snapshot = await rateService.GetLatestRateAsync(FromCurrencyOption.Code, ToCurrencyOption.Code);
            store?.SaveCachedRate(snapshot);
        }
        catch (Exception)
        {
            var cached = store?.LoadCachedRate(FromCurrencyOption.Code, ToCurrencyOption.Code);
            if (cached is null)
            {
                ErrorText = localize("Error_Currency_RateUnavailable");
                return;
            }

            snapshot = cached;
            usedCache = true;
        }

        var result = amount * snapshot.Rate;
        var formatted = NumericFormatter.Format(result);
        ResultText = $"{formatted} {snapshot.ToCurrency}";
        var rateText = NumericFormatter.Format(snapshot.Rate);
        RateInfoText = string.Format(
            CultureInfo.InvariantCulture,
            usedCache ? localize("Currency_Rate_Cached") : localize("Currency_Rate_Updated"),
            snapshot.FromCurrency,
            snapshot.ToCurrency,
            rateText,
            snapshot.FetchedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));

        AddRecent(new CurrencyConversionRecord(
            snapshot.FromCurrency,
            snapshot.ToCurrency,
            AmountText,
            formatted,
            snapshot.Rate,
            snapshot.FetchedAt));
    }

    [RelayCommand]
    private void AddFavorite()
    {
        if (FromCurrencyOption is null || ToCurrencyOption is null)
        {
            return;
        }

        var pair = new CurrencyPair(FromCurrencyOption.Code, ToCurrencyOption.Code);
        var existing = FavoritePairs.FirstOrDefault(item => IsSamePair(item, pair));
        if (existing is not null)
        {
            FavoritePairs.Remove(existing);
        }

        FavoritePairs.Insert(0, ToPairItem(pair));
        while (FavoritePairs.Count > 5)
        {
            FavoritePairs.RemoveAt(FavoritePairs.Count - 1);
        }

        store?.SaveFavorites(FavoritePairs.Select(item => new CurrencyPair(item.FromCurrency, item.ToCurrency)).ToList());
    }

    [RelayCommand]
    private void UsePair(CurrencyPairItem? pair)
    {
        if (pair is null)
        {
            return;
        }

        FromCurrency = pair.FromCurrency;
        ToCurrency = pair.ToCurrency;
        if (!string.IsNullOrWhiteSpace(pair.Amount))
        {
            AmountText = pair.Amount;
        }
    }

    [RelayCommand]
    private void DeleteFavorite(CurrencyPairItem? pair)
    {
        if (pair is null)
        {
            return;
        }

        var existing = FavoritePairs.FirstOrDefault(item =>
            item.FromCurrency == pair.FromCurrency
            && item.ToCurrency == pair.ToCurrency);
        if (existing is null)
        {
            return;
        }

        FavoritePairs.Remove(existing);
        store?.SaveFavorites(FavoritePairs.Select(item => new CurrencyPair(item.FromCurrency, item.ToCurrency)).ToList());
    }

    private void AddRecent(CurrencyConversionRecord record)
    {
        var existing = RecentConversions.FirstOrDefault(item =>
            item.FromCurrency == record.FromCurrency
            && item.ToCurrency == record.ToCurrency
            && item.Amount == record.Amount);
        if (existing is not null)
        {
            RecentConversions.Remove(existing);
        }

        RecentConversions.Insert(0, ToPairItem(new CurrencyPair(record.FromCurrency, record.ToCurrency), record.Amount, record.Result));
        while (RecentConversions.Count > 5)
        {
            RecentConversions.RemoveAt(RecentConversions.Count - 1);
        }

        store?.SaveRecent(RecentConversions
            .Select(item => new CurrencyConversionRecord(
                item.FromCurrency,
                item.ToCurrency,
                item.Amount ?? string.Empty,
                item.Result ?? string.Empty,
                0m,
                DateTimeOffset.Now))
            .ToList());
    }

    private static CurrencyPairItem ToPairItem(CurrencyPair pair, string? amount = null, string? result = null)
    {
        var label = $"{pair.FromCurrency} → {pair.ToCurrency}";
        if (!string.IsNullOrWhiteSpace(amount) && !string.IsNullOrWhiteSpace(result))
        {
            label = $"{amount} {pair.FromCurrency} = {result} {pair.ToCurrency}";
        }

        return new CurrencyPairItem(pair.FromCurrency, pair.ToCurrency, label, amount, result);
    }

    private static bool IsSamePair(CurrencyPairItem item, CurrencyPair pair)
    {
        return item.FromCurrency == pair.FromCurrency
            && item.ToCurrency == pair.ToCurrency;
    }
}

using System.Collections.ObjectModel;
using System.Globalization;
using Calculator.Core;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ScientificCalculator.Mobile.Services;

namespace ScientificCalculator.Mobile.ViewModels;

public sealed record UnitCategoryOption(UnitCategory Category, string Label);

public sealed record UnitOption(string Code, string LabelKey, string Label);

public sealed record UnitPairItem(
    UnitCategory Category,
    string FromUnit,
    string ToUnit,
    string Label,
    string? Value = null,
    string? Result = null);

public sealed partial class UnitConverterViewModel : ObservableObject
{
    private readonly IUnitConversionStore? store;
    private readonly Func<string, string> localize;
    private CancellationTokenSource? convertDebounce;
    private bool isRefreshingUnits;
    private bool isInitializing = true;

    public UnitConverterViewModel()
        : this(null, key => key)
    {
    }

    public UnitConverterViewModel(IUnitConversionStore? store, Func<string, string>? localize = null)
    {
        this.store = store;
        this.localize = localize ?? (key => key);

        foreach (var category in Enum.GetValues<UnitCategory>())
        {
            CategoryOptions.Add(new UnitCategoryOption(category, this.localize($"Unit_Category_{category}")));
        }

        foreach (var favorite in store?.LoadFavorites() ?? [])
        {
            FavoritePairs.Add(ToPairItem(favorite));
        }

        foreach (var recent in store?.LoadRecent() ?? [])
        {
            RecentConversions.Add(ToPairItem(new UnitPair(recent.Category, recent.FromUnit, recent.ToUnit), recent.Value, recent.Result));
        }

        SelectedCategoryOption = CategoryOptions[0];
        ValueText = "1";
        RefreshUnits();
        Convert();
        isInitializing = false;
    }

    public ObservableCollection<UnitCategoryOption> CategoryOptions { get; } = [];

    public ObservableCollection<UnitOption> UnitOptions { get; } = [];

    public ObservableCollection<UnitPairItem> FavoritePairs { get; } = [];

    public ObservableCollection<UnitPairItem> RecentConversions { get; } = [];

    public UnitCategory SelectedCategory => SelectedCategoryOption?.Category ?? UnitCategory.Length;

    public string? FromUnit
    {
        get => FromUnitOption?.Code;
        set => FromUnitOption = UnitOptions.FirstOrDefault(unit => string.Equals(unit.Code, value, StringComparison.OrdinalIgnoreCase));
    }

    public string? ToUnit
    {
        get => ToUnitOption?.Code;
        set => ToUnitOption = UnitOptions.FirstOrDefault(unit => string.Equals(unit.Code, value, StringComparison.OrdinalIgnoreCase));
    }

    [ObservableProperty]
    private UnitCategoryOption? selectedCategoryOption;

    [ObservableProperty]
    private UnitOption? fromUnitOption;

    [ObservableProperty]
    private UnitOption? toUnitOption;

    [ObservableProperty]
    private string valueText = "1";

    [ObservableProperty]
    private string resultText = "0";

    [ObservableProperty]
    private string errorText = string.Empty;

    partial void OnSelectedCategoryOptionChanged(UnitCategoryOption? value)
    {
        RefreshUnits();
    }

    partial void OnFromUnitOptionChanged(UnitOption? value)
    {
        SaveLastPairAndQueue();
    }

    partial void OnToUnitOptionChanged(UnitOption? value)
    {
        SaveLastPairAndQueue();
    }

    partial void OnValueTextChanged(string value)
    {
        QueueConvert();
    }

    [RelayCommand]
    private void Convert()
    {
        ErrorText = string.Empty;
        if (FromUnitOption is null
            || ToUnitOption is null
            || !decimal.TryParse(ValueText, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
        {
            ErrorText = localize("Error_Unit_Input");
            return;
        }

        try
        {
            var converted = UnitConverter.Convert(value, SelectedCategory, FromUnitOption.Code, ToUnitOption.Code);
            var formattedValue = NumericFormatter.Format(converted);
            ResultText = $"{formattedValue} {ToUnitOption.Code}";
            if (!isInitializing)
            {
                AddRecent(new UnitConversionRecord(SelectedCategory, FromUnitOption.Code, ToUnitOption.Code, ValueText, formattedValue));
            }
        }
        catch (InvalidOperationException)
        {
            ErrorText = localize("Error_Unit_Unsupported");
        }
    }

    [RelayCommand]
    private void PinCurrentPair()
    {
        if (FromUnitOption is null || ToUnitOption is null)
        {
            return;
        }

        var pair = new UnitPair(SelectedCategory, FromUnitOption.Code, ToUnitOption.Code);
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

        store?.SaveFavorites(FavoritePairs.Select(item => new UnitPair(item.Category, item.FromUnit, item.ToUnit)).ToList());
    }

    [RelayCommand]
    private void UsePair(UnitPairItem? pair)
    {
        if (pair is null)
        {
            return;
        }

        SelectedCategoryOption = CategoryOptions.FirstOrDefault(option => option.Category == pair.Category);
        FromUnit = pair.FromUnit;
        ToUnit = pair.ToUnit;
        if (!string.IsNullOrWhiteSpace(pair.Value))
        {
            ValueText = pair.Value;
        }

        Convert();
    }

    [RelayCommand]
    private void DeleteFavorite(UnitPairItem? pair)
    {
        if (pair is null)
        {
            return;
        }

        var existing = FavoritePairs.FirstOrDefault(item =>
            item.Category == pair.Category
            && item.FromUnit == pair.FromUnit
            && item.ToUnit == pair.ToUnit);
        if (existing is null)
        {
            return;
        }

        FavoritePairs.Remove(existing);
        store?.SaveFavorites(FavoritePairs.Select(item => new UnitPair(item.Category, item.FromUnit, item.ToUnit)).ToList());
    }

    private void RefreshUnits()
    {
        if (SelectedCategoryOption is null)
        {
            return;
        }

        isRefreshingUnits = true;
        UnitOptions.Clear();
        foreach (var definition in UnitConverter.GetUnitDefinitions(SelectedCategory))
        {
            UnitOptions.Add(new UnitOption(definition.Code, definition.LabelKey, localize(definition.LabelKey)));
        }

        var lastPair = store?.LoadLastPair(SelectedCategory);
        FromUnit = lastPair?.FromUnit ?? UnitOptions.FirstOrDefault()?.Code;
        ToUnit = lastPair?.ToUnit ?? (UnitOptions.Count > 1 ? UnitOptions[1].Code : UnitOptions.FirstOrDefault()?.Code);
        isRefreshingUnits = false;
        QueueConvert();
    }

    private void SaveLastPairAndQueue()
    {
        if (!isRefreshingUnits && FromUnitOption is not null && ToUnitOption is not null)
        {
            store?.SaveLastPair(new UnitPair(SelectedCategory, FromUnitOption.Code, ToUnitOption.Code));
        }

        QueueConvert();
    }

    private void AddRecent(UnitConversionRecord record)
    {
        var existing = RecentConversions.FirstOrDefault(item =>
            item.Category == record.Category
            && item.FromUnit == record.FromUnit
            && item.ToUnit == record.ToUnit);
        if (existing is not null)
        {
            RecentConversions.Remove(existing);
        }

        RecentConversions.Insert(0, ToPairItem(new UnitPair(record.Category, record.FromUnit, record.ToUnit), record.Value, record.Result));
        while (RecentConversions.Count > 5)
        {
            RecentConversions.RemoveAt(RecentConversions.Count - 1);
        }

        store?.SaveRecent(RecentConversions
            .Select(item => new UnitConversionRecord(item.Category, item.FromUnit, item.ToUnit, item.Value ?? string.Empty, item.Result ?? string.Empty))
            .ToList());
    }

    private void QueueConvert()
    {
        if (isInitializing)
        {
            return;
        }

        convertDebounce?.Cancel();
        convertDebounce = new CancellationTokenSource();
        var token = convertDebounce.Token;
        _ = ConvertAfterDelayAsync(token);
    }

    private async Task ConvertAfterDelayAsync(CancellationToken token)
    {
        try
        {
            await Task.Delay(100, token);
            if (!token.IsCancellationRequested)
            {
                Convert();
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private UnitPairItem ToPairItem(UnitPair pair, string? value = null, string? result = null)
    {
        var fromLabel = UnitConverter.GetUnitDefinitions(pair.Category).First(unit => unit.Code == pair.FromUnit).LabelKey;
        var toLabel = UnitConverter.GetUnitDefinitions(pair.Category).First(unit => unit.Code == pair.ToUnit).LabelKey;
        var label = $"{localize(fromLabel)} → {localize(toLabel)}";
        if (!string.IsNullOrWhiteSpace(value) && !string.IsNullOrWhiteSpace(result))
        {
            label = $"{value} {pair.FromUnit} = {result} {pair.ToUnit}";
        }

        return new UnitPairItem(pair.Category, pair.FromUnit, pair.ToUnit, label, value, result);
    }

    private static bool IsSamePair(UnitPairItem item, UnitPair pair)
    {
        return item.Category == pair.Category
            && item.FromUnit == pair.FromUnit
            && item.ToUnit == pair.ToUnit;
    }
}

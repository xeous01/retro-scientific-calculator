using System.Collections.ObjectModel;
using Calculator.Core;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ScientificCalculator.Mobile.Services;

namespace ScientificCalculator.Mobile.ViewModels;

public sealed record ProgrammerBaseOption(string Code, string Label);

public sealed record ProgrammerPairItem(
    string FromBase,
    string ToBase,
    string Label,
    string? Value = null,
    string? Result = null);

public sealed partial class ProgrammerViewModel : ObservableObject
{
    private readonly IProgrammerConversionStore? store;
    private readonly Func<string, string> localize;
    private bool isInitializing = true;

    public ProgrammerViewModel()
        : this(null, key => key)
    {
    }

    public ProgrammerViewModel(IProgrammerConversionStore? store, Func<string, string>? localize = null)
    {
        this.store = store;
        this.localize = localize ?? (key => key);

        BaseOptions.Add(new ProgrammerBaseOption("BIN", this.localize("Programmer_Bin")));
        BaseOptions.Add(new ProgrammerBaseOption("OCT", this.localize("Programmer_Oct")));
        BaseOptions.Add(new ProgrammerBaseOption("DEC", this.localize("Programmer_Dec")));
        BaseOptions.Add(new ProgrammerBaseOption("HEX", this.localize("Programmer_Hex")));

        foreach (var favorite in store?.LoadFavorites() ?? [])
        {
            FavoritePairs.Add(ToPairItem(favorite));
        }

        foreach (var recent in store?.LoadRecent() ?? [])
        {
            RecentConversions.Add(ToPairItem(new ProgrammerBasePair(recent.FromBase, recent.ToBase), recent.Value, recent.Result));
        }

        var lastPair = store?.LoadLastPair();
        FromBase = lastPair?.FromBase ?? "DEC";
        ToBase = lastPair?.ToBase ?? "HEX";
        ValueText = "1";
        Convert();
        isInitializing = false;
    }

    public ObservableCollection<ProgrammerBaseOption> BaseOptions { get; } = [];

    public ObservableCollection<ProgrammerPairItem> FavoritePairs { get; } = [];

    public ObservableCollection<ProgrammerPairItem> RecentConversions { get; } = [];

    public ProgrammerBaseOption? FromBaseOption
    {
        get => BaseOptions.FirstOrDefault(option => option.Code == FromBase);
        set => FromBase = value?.Code ?? FromBase;
    }

    public ProgrammerBaseOption? ToBaseOption
    {
        get => BaseOptions.FirstOrDefault(option => option.Code == ToBase);
        set => ToBase = value?.Code ?? ToBase;
    }

    [ObservableProperty]
    private string valueText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FromBaseOption))]
    private string fromBase = "DEC";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ToBaseOption))]
    private string toBase = "HEX";

    [ObservableProperty]
    private string resultText = string.Empty;

    [ObservableProperty]
    private string errorText = string.Empty;

    partial void OnValueTextChanged(string value)
    {
        if (!isInitializing)
        {
            Convert();
        }
    }

    partial void OnFromBaseChanged(string value)
    {
        SaveLastPairAndConvert();
    }

    partial void OnToBaseChanged(string value)
    {
        SaveLastPairAndConvert();
    }

    [RelayCommand]
    private void Convert()
    {
        ErrorText = string.Empty;
        try
        {
            var result = BaseConverter.Convert(ValueText, ParseBase(FromBase), ParseBase(ToBase));
            ResultText = $"{result} {ToBase}";
            if (!isInitializing)
            {
                AddRecent(new ProgrammerConversionRecord(FromBase, ToBase, ValueText.Trim(), result));
            }
        }
        catch (InvalidOperationException)
        {
            ErrorText = localize("Error_Programmer_Input");
        }
    }

    [RelayCommand]
    private void PinCurrentPair()
    {
        var pair = new ProgrammerBasePair(FromBase, ToBase);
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

        store?.SaveFavorites(FavoritePairs.Select(item => new ProgrammerBasePair(item.FromBase, item.ToBase)).ToList());
    }

    [RelayCommand]
    private void UsePair(ProgrammerPairItem? pair)
    {
        if (pair is null)
        {
            return;
        }

        FromBase = pair.FromBase;
        ToBase = pair.ToBase;
        if (!string.IsNullOrWhiteSpace(pair.Value))
        {
            ValueText = pair.Value;
        }

        Convert();
    }

    [RelayCommand]
    private void DeleteFavorite(ProgrammerPairItem? pair)
    {
        if (pair is null)
        {
            return;
        }

        var existing = FavoritePairs.FirstOrDefault(item =>
            item.FromBase == pair.FromBase &&
            item.ToBase == pair.ToBase);
        if (existing is null)
        {
            return;
        }

        FavoritePairs.Remove(existing);
        store?.SaveFavorites(FavoritePairs.Select(item => new ProgrammerBasePair(item.FromBase, item.ToBase)).ToList());
    }

    private void SaveLastPairAndConvert()
    {
        if (isInitializing)
        {
            return;
        }

        store?.SaveLastPair(new ProgrammerBasePair(FromBase, ToBase));
        Convert();
    }

    private void AddRecent(ProgrammerConversionRecord record)
    {
        var existing = RecentConversions.FirstOrDefault(item =>
            item.FromBase == record.FromBase &&
            item.ToBase == record.ToBase);
        if (existing is not null)
        {
            RecentConversions.Remove(existing);
        }

        RecentConversions.Insert(0, ToPairItem(new ProgrammerBasePair(record.FromBase, record.ToBase), record.Value, record.Result));
        while (RecentConversions.Count > 5)
        {
            RecentConversions.RemoveAt(RecentConversions.Count - 1);
        }

        store?.SaveRecent(RecentConversions
            .Select(item => new ProgrammerConversionRecord(item.FromBase, item.ToBase, item.Value ?? string.Empty, item.Result ?? string.Empty))
            .ToList());
    }

    private ProgrammerPairItem ToPairItem(ProgrammerBasePair pair, string? value = null, string? result = null)
    {
        var label = $"{pair.FromBase} -> {pair.ToBase}";
        if (!string.IsNullOrWhiteSpace(value) && !string.IsNullOrWhiteSpace(result))
        {
            label = $"{value} {pair.FromBase} = {result} {pair.ToBase}";
        }

        return new ProgrammerPairItem(pair.FromBase, pair.ToBase, label, value, result);
    }

    private static bool IsSamePair(ProgrammerPairItem item, ProgrammerBasePair pair)
    {
        return item.FromBase == pair.FromBase && item.ToBase == pair.ToBase;
    }

    private static NumberBase ParseBase(string code)
    {
        return code switch
        {
            "BIN" => NumberBase.Binary,
            "OCT" => NumberBase.Octal,
            "HEX" => NumberBase.Hexadecimal,
            _ => NumberBase.Decimal
        };
    }
}

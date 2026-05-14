using Calculator.Core;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Globalization;

namespace ScientificCalculator.Mobile.ViewModels;

public sealed partial class UnitConverterViewModel : ObservableObject
{
    public UnitConverterViewModel()
    {
        foreach (var category in Enum.GetValues<UnitCategory>())
        {
            Categories.Add(category);
        }

        SelectedCategory = Categories[0];
        ValueText = "1";
        RefreshUnits();
    }

    public ObservableCollection<UnitCategory> Categories { get; } = [];

    public ObservableCollection<string> Units { get; } = [];

    [ObservableProperty]
    private UnitCategory selectedCategory;

    [ObservableProperty]
    private string? fromUnit;

    [ObservableProperty]
    private string? toUnit;

    [ObservableProperty]
    private string valueText = "1";

    [ObservableProperty]
    private string resultText = "0";

    [ObservableProperty]
    private string errorText = string.Empty;

    partial void OnSelectedCategoryChanged(UnitCategory value)
    {
        RefreshUnits();
    }

    [RelayCommand]
    private void Convert()
    {
        ErrorText = string.Empty;
        if (FromUnit is null
            || ToUnit is null
            || !decimal.TryParse(ValueText, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
        {
            ErrorText = "Error_Unit_Input";
            return;
        }

        try
        {
            var converted = UnitConverter.Convert(value, SelectedCategory, FromUnit, ToUnit);
            ResultText = converted.ToString("G12", CultureInfo.InvariantCulture);
        }
        catch (InvalidOperationException)
        {
            ErrorText = "Error_Unit_Unsupported";
        }
    }

    private void RefreshUnits()
    {
        Units.Clear();
        foreach (var unit in UnitConverter.GetUnits(SelectedCategory))
        {
            Units.Add(unit);
        }

        FromUnit = Units.FirstOrDefault();
        ToUnit = Units.Count > 1 ? Units[1] : Units.FirstOrDefault();
    }
}

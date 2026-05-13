using Calculator.Core;
using System.Globalization;

namespace ScientificCalculator.Mobile.Pages;

public partial class UnitConverterPage : ContentPage
{
    public UnitConverterPage()
    {
        InitializeComponent();
        CategoryPicker.ItemsSource = Enum.GetValues<UnitCategory>().Select(value => value.ToString()).ToList();
        CategoryPicker.SelectedIndex = 0;
        ValueEntry.Text = "1";
    }

    private void CategoryPicker_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (CategoryPicker.SelectedIndex < 0)
        {
            return;
        }

        var category = Enum.GetValues<UnitCategory>()[CategoryPicker.SelectedIndex];
        var units = UnitConverter.GetUnits(category).ToList();
        FromUnitPicker.ItemsSource = units;
        ToUnitPicker.ItemsSource = units.ToList();
        FromUnitPicker.SelectedIndex = 0;
        ToUnitPicker.SelectedIndex = units.Count > 1 ? 1 : 0;
    }

    private async void Convert_Clicked(object? sender, EventArgs e)
    {
        if (CategoryPicker.SelectedIndex < 0
            || FromUnitPicker.SelectedItem is not string fromUnit
            || ToUnitPicker.SelectedItem is not string toUnit
            || !decimal.TryParse(ValueEntry.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
        {
            await DisplayAlert("Unit Converter", "Enter a valid number and units.", "OK");
            return;
        }

        try
        {
            var category = Enum.GetValues<UnitCategory>()[CategoryPicker.SelectedIndex];
            var converted = UnitConverter.Convert(value, category, fromUnit, toUnit);
            ResultLabel.Text = converted.ToString("G12", CultureInfo.InvariantCulture);
        }
        catch (InvalidOperationException exception)
        {
            await DisplayAlert("Unit Converter", exception.Message, "OK");
        }
    }
}

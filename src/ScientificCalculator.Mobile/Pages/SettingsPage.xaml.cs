using Microsoft.Extensions.DependencyInjection;
using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile.Pages;

public partial class SettingsPage : ContentPage
{
    public SettingsPage()
    {
        InitializeComponent();
        BindingContext = Application.Current?.Handler?.MauiContext?.Services.GetService<SettingsViewModel>()
            ?? throw new InvalidOperationException("SettingsViewModel is not registered in the MAUI service provider.");
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        ApplyResponsiveLayout(width > height);
    }

    private void ApplyResponsiveLayout(bool isLandscape)
    {
        SettingsLayout.RowDefinitions.Clear();
        SettingsLayout.ColumnDefinitions.Clear();

        if (isLandscape)
        {
            SettingsLayout.RowDefinitions.Add(new RowDefinition(GridLength.Star));
            SettingsLayout.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            SettingsLayout.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

            Place(SettingsHeader, 0, 0);
            Place(SettingsInfoPanel, 0, 0);
            return;
        }

        SettingsLayout.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        SettingsLayout.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        Place(SettingsHeader, 0, 0);
        Place(SettingsInfoPanel, 0, 0);
    }

    private static void Place(View view, int row, int column, int columnSpan = 1)
    {
        Grid.SetRow(view, row);
        Grid.SetColumn(view, column);
        Grid.SetColumnSpan(view, columnSpan);
    }
}

using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile.Pages;

public partial class UnitConverterPage : ContentPage
{
    public IRelayCommand<UnitPairItem?>? UsePairCommand =>
        (BindingContext as UnitConverterViewModel)?.UsePairCommand;

    public IRelayCommand<UnitPairItem?>? DeleteFavoriteCommand =>
        (BindingContext as UnitConverterViewModel)?.DeleteFavoriteCommand;

    public UnitConverterPage()
    {
        InitializeComponent();
        BindingContext = Application.Current?.Handler?.MauiContext?.Services.GetService<UnitConverterViewModel>()
            ?? throw new InvalidOperationException("UnitConverterViewModel is not registered in the MAUI service provider.");
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        OnPropertyChanged(nameof(UsePairCommand));
        OnPropertyChanged(nameof(DeleteFavoriteCommand));
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        ApplyResponsiveLayout(width > height);
    }

    private void ApplyResponsiveLayout(bool isLandscape)
    {
        UnitsLayout.RowDefinitions.Clear();
        UnitsLayout.ColumnDefinitions.Clear();

        if (isLandscape)
        {
            UnitsLayout.RowDefinitions.Add(new RowDefinition(GridLength.Star));
            UnitsLayout.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(0.46, GridUnitType.Star)));
            UnitsLayout.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(0.54, GridUnitType.Star)));

            Place(UnitsHeader, 0, 0, 2);
            Place(UnitsControlPanel, 0, 0);
            Place(UnitsListsPanel, 0, 1);
            UnitsListsPanel.InvalidateMeasure();
            return;
        }

        for (var i = 0; i < 2; i++)
        {
            UnitsLayout.RowDefinitions.Add(new RowDefinition(i == 0 ? GridLength.Auto : GridLength.Star));
        }

        UnitsLayout.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        Place(UnitsHeader, 0, 0);
        Place(UnitsControlPanel, 0, 0);
        Place(UnitsListsPanel, 1, 0);
        UnitsListsPanel.InvalidateMeasure();
    }

    private static void Place(View view, int row, int column, int columnSpan = 1)
    {
        Grid.SetRow(view, row);
        Grid.SetColumn(view, column);
        Grid.SetColumnSpan(view, columnSpan);
    }
}

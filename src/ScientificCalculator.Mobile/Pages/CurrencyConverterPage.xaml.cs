using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile.Pages;

public partial class CurrencyConverterPage : ContentPage
{
    public IRelayCommand<CurrencyPairItem?>? UsePairCommand =>
        (BindingContext as CurrencyConverterViewModel)?.UsePairCommand;

    public IRelayCommand<CurrencyPairItem?>? DeleteFavoriteCommand =>
        (BindingContext as CurrencyConverterViewModel)?.DeleteFavoriteCommand;

    public CurrencyConverterPage()
    {
        InitializeComponent();
        BindingContext = Application.Current?.Handler?.MauiContext?.Services.GetService<CurrencyConverterViewModel>()
            ?? throw new InvalidOperationException("CurrencyConverterViewModel is not registered in the MAUI service provider.");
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
        CurrencyLayout.RowDefinitions.Clear();
        CurrencyLayout.ColumnDefinitions.Clear();

        if (isLandscape)
        {
            CurrencyLayout.RowDefinitions.Add(new RowDefinition(GridLength.Star));
            CurrencyLayout.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(0.46, GridUnitType.Star)));
            CurrencyLayout.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(0.54, GridUnitType.Star)));

            Place(CurrencyControlPanel, 0, 0);
            Place(CurrencyListsPanel, 0, 1);
            CurrencyListsPanel.InvalidateMeasure();
            return;
        }

        CurrencyLayout.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        CurrencyLayout.RowDefinitions.Add(new RowDefinition(GridLength.Star));
        CurrencyLayout.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        Place(CurrencyControlPanel, 0, 0);
        Place(CurrencyListsPanel, 1, 0);
        CurrencyListsPanel.InvalidateMeasure();
    }

    private static void Place(View view, int row, int column)
    {
        Grid.SetRow(view, row);
        Grid.SetColumn(view, column);
        Grid.SetColumnSpan(view, 1);
    }
}

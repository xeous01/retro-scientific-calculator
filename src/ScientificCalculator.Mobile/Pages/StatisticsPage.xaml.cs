using Microsoft.Extensions.DependencyInjection;
using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile.Pages;

public partial class StatisticsPage : ContentPage
{
    public StatisticsPage()
    {
        InitializeComponent();
        BindingContext = Application.Current?.Handler?.MauiContext?.Services.GetService<StatisticsViewModel>()
            ?? throw new InvalidOperationException("StatisticsViewModel is not registered in the MAUI service provider.");
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        ApplyResponsiveLayout(width > height);
    }

    private void ApplyResponsiveLayout(bool isLandscape)
    {
        StatsLayout.RowDefinitions.Clear();
        StatsLayout.ColumnDefinitions.Clear();

        if (isLandscape)
        {
            StatsLayout.RowDefinitions.Add(new RowDefinition(GridLength.Star));
            StatsLayout.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(0.46, GridUnitType.Star)));
            StatsLayout.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(0.54, GridUnitType.Star)));

            Place(StatsHeader, 0, 0, 2);
            Place(StatsInputPanel, 0, 0);
            Place(StatsResultPanel, 0, 1);
            StatsResultPanel.HeightRequest = 410;
            return;
        }

        for (var i = 0; i < 2; i++)
        {
            StatsLayout.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        }

        StatsLayout.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        Place(StatsHeader, 0, 0);
        Place(StatsInputPanel, 0, 0);
        Place(StatsResultPanel, 1, 0);
        StatsResultPanel.HeightRequest = 360;
    }

    private static void Place(View view, int row, int column, int columnSpan = 1)
    {
        Grid.SetRow(view, row);
        Grid.SetColumn(view, column);
        Grid.SetColumnSpan(view, columnSpan);
    }
}

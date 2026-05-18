using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile.Pages;

public partial class ProgrammerPage : ContentPage
{
    public IRelayCommand<ProgrammerPairItem?>? UsePairCommand =>
        (BindingContext as ProgrammerViewModel)?.UsePairCommand;

    public IRelayCommand<ProgrammerPairItem?>? DeleteFavoriteCommand =>
        (BindingContext as ProgrammerViewModel)?.DeleteFavoriteCommand;

    public ProgrammerPage()
    {
        InitializeComponent();
        BindingContext = Application.Current?.Handler?.MauiContext?.Services.GetService<ProgrammerViewModel>()
            ?? throw new InvalidOperationException("ProgrammerViewModel is not registered in the MAUI service provider.");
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
        ProgrammerLayout.RowDefinitions.Clear();
        ProgrammerLayout.ColumnDefinitions.Clear();

        if (isLandscape)
        {
            ProgrammerLayout.RowDefinitions.Add(new RowDefinition(GridLength.Star));
            ProgrammerLayout.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(0.46, GridUnitType.Star)));
            ProgrammerLayout.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(0.54, GridUnitType.Star)));

            Place(ProgrammerHeader, 0, 0, 2);
            Place(ProgrammerControlPanel, 0, 0);
            Place(ProgrammerListsPanel, 0, 1);
            ProgrammerListsPanel.InvalidateMeasure();
            return;
        }

        for (var i = 0; i < 2; i++)
        {
            ProgrammerLayout.RowDefinitions.Add(new RowDefinition(i == 0 ? GridLength.Auto : GridLength.Star));
        }

        ProgrammerLayout.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        Place(ProgrammerHeader, 0, 0);
        Place(ProgrammerControlPanel, 0, 0);
        Place(ProgrammerListsPanel, 1, 0);
        ProgrammerListsPanel.InvalidateMeasure();
    }

    private static void Place(View view, int row, int column, int columnSpan = 1)
    {
        Grid.SetRow(view, row);
        Grid.SetColumn(view, column);
        Grid.SetColumnSpan(view, columnSpan);
    }
}

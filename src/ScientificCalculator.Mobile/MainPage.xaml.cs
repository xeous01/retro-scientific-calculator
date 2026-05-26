using Calculator.Core;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using ScientificCalculator.Mobile.Services;
using ScientificCalculator.Mobile.ViewModels;
using ScientificCalculator.Mobile.Views;
using System.ComponentModel;

namespace ScientificCalculator.Mobile;

public partial class MainPage : ContentPage
{
    private MainViewModel ViewModel => (MainViewModel)BindingContext;
    private HistoryOverlayView? historyOverlay;
    private CoachmarkOverlayView? coachmarkOverlay;
    private bool historyLoadScheduled;

    private const string CoachmarkDismissedKey = "ui.coachmark.dismissed";

    public IAsyncRelayCommand<StandardHistoryEntry?>? EditHistoryNoteCommand =>
        (BindingContext as MainViewModel)?.EditHistoryNoteCommand;

    public IRelayCommand<StandardHistoryEntry?>? DeleteHistoryEntryCommand =>
        (BindingContext as MainViewModel)?.DeleteHistoryEntryCommand;

    public IRelayCommand<StandardHistoryEntry?>? UseHistoryEntryCommand =>
        (BindingContext as MainViewModel)?.UseHistoryEntryCommand;

    public MainPage()
    {
        InitializeComponent();
        BindingContext = Application.Current?.Handler?.MauiContext?.Services.GetService<MainViewModel>()
            ?? throw new InvalidOperationException("MainViewModel is not registered in the MAUI service provider.");
        ViewModel.PropertyChanged += OnViewModelPropertyChanged;
        ViewModel.ConfigureCoachmark(
            initiallyVisible: !Preferences.Default.Get(CoachmarkDismissedKey, false),
            onDismissed: () => Preferences.Default.Set(CoachmarkDismissedKey, true));
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        ScheduleDeferredHistoryLoad();
    }

    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();
        OnPropertyChanged(nameof(EditHistoryNoteCommand));
        OnPropertyChanged(nameof(DeleteHistoryEntryCommand));
        OnPropertyChanged(nameof(UseHistoryEntryCommand));

        if (historyOverlay is not null)
        {
            historyOverlay.BindingContext = BindingContext;
        }

        if (coachmarkOverlay is not null)
        {
            coachmarkOverlay.BindingContext = BindingContext;
        }
    }

    protected override bool OnBackButtonPressed()
    {
        return ViewModel.TryHandleBackNavigation() || base.OnBackButtonPressed();
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        ViewModel.SetViewportSize(width, height);
        ApplyCalculatorContentRows();
    }

    private void ApplyCalculatorContentRows()
    {
        if (ViewModel.IsLandscape)
        {
            CalculatorDisplayRow.Height = new GridLength(120);
            CalculatorToolbarRow.Height = new GridLength(36);
            CalculatorScientificRow.Height = new GridLength(1, GridUnitType.Star);
            CalculatorKeypadRow.Height = new GridLength(0);
            return;
        }

        CalculatorDisplayRow.Height = new GridLength(S22UltraSizing.PortraitDisplayHeightDp);
        CalculatorToolbarRow.Height = new GridLength(ViewModel.PortraitToolbarHeight);
        CalculatorScientificRow.Height = GridLength.Auto;
        CalculatorKeypadRow.Height = new GridLength(1, GridUnitType.Star);
    }

    private void OnExpressionEntryFocused(object sender, FocusEventArgs e)
    {
        ViewModel.BeginExpressionEditing();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.ExpressionUnfocusRequestTick))
        {
            ExpressionEntry.Unfocus();
        }

        if (e.PropertyName == nameof(MainViewModel.IsHistoryExpanded) && ViewModel.IsHistoryExpanded)
        {
            EnsureHistoryOverlay();
        }

        if (e.PropertyName == nameof(MainViewModel.IsCoachmarkVisible) && ViewModel.IsCoachmarkVisible)
        {
            EnsureCoachmarkOverlay();
        }
    }

    private void EnsureHistoryOverlay()
    {
        if (historyOverlay is not null)
        {
            return;
        }

        historyOverlay = new HistoryOverlayView
        {
            BindingContext = BindingContext
        };
        OverlayHost.Children.Add(historyOverlay);
    }

    private void EnsureCoachmarkOverlay()
    {
        if (coachmarkOverlay is not null)
        {
            return;
        }

        coachmarkOverlay = new CoachmarkOverlayView
        {
            BindingContext = BindingContext
        };
        OverlayHost.Children.Add(coachmarkOverlay);
    }

    private void ScheduleDeferredHistoryLoad()
    {
        if (historyLoadScheduled)
        {
            return;
        }

        historyLoadScheduled = true;
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(250), () =>
        {
            _ = ViewModel.LoadHistoryAsync();
        });
    }
}

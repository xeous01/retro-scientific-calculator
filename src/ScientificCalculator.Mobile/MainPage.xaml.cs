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
    private const double PortraitGapDp = 4.0;
    private const double PortraitFrameSafetyInsetDp = 0.0;
    private const int PortraitKeypadButtonRows = 7;

    private MainViewModel ViewModel => (MainViewModel)BindingContext;
    private HistoryOverlayView? historyOverlay;
    private CoachmarkOverlayView? coachmarkOverlay;
    private bool historyLoadScheduled;
    private bool portraitRowRefreshQueued;
    private int portraitRowRefreshRetries;
    private double lastStablePortraitContentHeight;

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
            CalculatorDisplayRow.Height = new GridLength(ViewModel.LandscapeDisplayHeight);
            CalculatorDisplayGapRow.Height = new GridLength(1, GridUnitType.Star);
            CalculatorToolbarRow.Height = new GridLength(0);
            CalculatorToolbarGapRow.Height = new GridLength(0);
            CalculatorScientificRow.Height = new GridLength(0);
            CalculatorScientificGapRow.Height = new GridLength(0);
            CalculatorKeypadRow.Height = new GridLength(0);
            DisplayPanel.HeightRequest = ViewModel.LandscapeDisplayHeight;
            DisplayPanel.TranslationY = 0;
            return;
        }

        var visibleScientificRows = ViewModel.IsPortraitScientificMode ? 2 : 0;
        var visibleButtonRows = 1 + visibleScientificRows + PortraitKeypadButtonRows;
        var visibleGaps = visibleButtonRows;
        var contentHeight = CalculatorContent.Height - PortraitFrameSafetyInsetDp;
        if (!IsUsablePortraitContentHeight(contentHeight))
        {
            QueuePortraitRowRefresh();
            return;
        }

        portraitRowRefreshRetries = 0;
        lastStablePortraitContentHeight = Math.Max(lastStablePortraitContentHeight, contentHeight);
        var buttonRowHeight = Math.Max(
            0,
            (contentHeight - S22UltraSizing.PortraitDisplayHeightDp - (visibleGaps * PortraitGapDp)) / visibleButtonRows);

        CalculatorDisplayRow.Height = new GridLength(S22UltraSizing.PortraitDisplayHeightDp);
        CalculatorDisplayGapRow.Height = new GridLength(PortraitGapDp);
        CalculatorToolbarRow.Height = new GridLength(buttonRowHeight);
        CalculatorToolbarGapRow.Height = new GridLength(PortraitGapDp);
        CalculatorScientificRow.Height = ViewModel.IsPortraitScientificMode
            ? new GridLength((2 * buttonRowHeight) + PortraitGapDp)
            : new GridLength(0);
        CalculatorScientificGapRow.Height = ViewModel.IsPortraitScientificMode ? new GridLength(PortraitGapDp) : new GridLength(0);
        CalculatorKeypadRow.Height = new GridLength((PortraitKeypadButtonRows * buttonRowHeight) + ((PortraitKeypadButtonRows - 1) * PortraitGapDp));
        ApplyPortraitButtonRowHeights(buttonRowHeight);
        DisplayPanel.HeightRequest = S22UltraSizing.PortraitDisplayHeightDp;
        DisplayPanel.TranslationY = 0;
    }

    private bool IsUsablePortraitContentHeight(double contentHeight)
    {
        if (contentHeight <= S22UltraSizing.PortraitDisplayHeightDp)
        {
            return false;
        }

        if (lastStablePortraitContentHeight > 0 && contentHeight < lastStablePortraitContentHeight * 0.85)
        {
            return false;
        }

        var visibleScientificRows = ViewModel.IsPortraitScientificMode ? 2 : 0;
        var visibleButtonRows = 1 + visibleScientificRows + PortraitKeypadButtonRows;
        var visibleGaps = visibleButtonRows;
        var buttonRowHeight = (contentHeight - S22UltraSizing.PortraitDisplayHeightDp - (visibleGaps * PortraitGapDp)) / visibleButtonRows;
        return buttonRowHeight >= 24.0 * ViewModel.Scale.ScaleY;
    }

    private void QueuePortraitRowRefresh()
    {
        if (portraitRowRefreshQueued)
        {
            return;
        }

        portraitRowRefreshQueued = true;
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(80), () =>
        {
            portraitRowRefreshQueued = false;
            if (portraitRowRefreshRetries++ >= 8)
            {
                return;
            }

            ApplyCalculatorContentRows();
        });
    }

    private void ApplyPortraitButtonRowHeights(double buttonRowHeight)
    {
        if (PortraitScientificPanel.RowDefinitions.Count >= 3)
        {
            PortraitScientificPanel.RowDefinitions[0].Height = new GridLength(buttonRowHeight);
            PortraitScientificPanel.RowDefinitions[1].Height = new GridLength(PortraitGapDp);
            PortraitScientificPanel.RowDefinitions[2].Height = new GridLength(buttonRowHeight);
        }

        for (var i = 0; i < KeypadGrid.RowDefinitions.Count; i++)
        {
            KeypadGrid.RowDefinitions[i].Height = new GridLength(i % 2 == 0 ? buttonRowHeight : PortraitGapDp);
        }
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

        if (e.PropertyName is nameof(MainViewModel.IsPortraitScientificMode)
            or nameof(MainViewModel.IsPortraitBasicMode)
            or nameof(MainViewModel.IsLandscapeScientificMode)
            or nameof(MainViewModel.IsLandscapeBasicMode)
            or nameof(MainViewModel.PortraitToolbarHeight)
            or nameof(MainViewModel.LandscapeDisplayHeight))
        {
            ApplyCalculatorContentRows();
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

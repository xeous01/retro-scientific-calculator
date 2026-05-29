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
    private const double PortraitFrameSafetyInsetDp = 0.0;
    private const double MinimumPortraitButtonRowHeightDp = 20.0;
    private const int MaxPortraitRowRefreshRetries = 20;
    private const int PortraitKeypadButtonRows = 7;

    private MainViewModel ViewModel => (MainViewModel)BindingContext;
    private HistoryOverlayView? historyOverlay;
    private CoachmarkOverlayView? coachmarkOverlay;
    private bool historyLoadScheduled;
    private bool portraitRowRefreshQueued;
    private int portraitRowRefreshRetries;
    private double lastStablePortraitContentHeight;
    private double lastAppliedPortraitContentHeight;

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
        CalculatorContentHost.SizeChanged += OnCalculatorContentSizeChanged;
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
            ViewModel.PortraitButtonRowHeight = 0;
            ApplyLcdContentRows(isLandscape: true);
            CalculatorDisplayRow.Height = new GridLength(ViewModel.LandscapeDisplayHeight);
            CalculatorDisplayGapRow.Height = new GridLength(ViewModel.LandscapeGap);
            CalculatorToolbarRow.Height = new GridLength(0);
            CalculatorToolbarGapRow.Height = new GridLength(0);
            CalculatorScientificRow.Height = new GridLength(0);
            CalculatorScientificGapRow.Height = new GridLength(0);
            CalculatorKeypadRow.Height = new GridLength(1, GridUnitType.Star);
            DisplayPanel.HeightRequest = ViewModel.LandscapeDisplayHeight;
            DisplayPanel.TranslationY = 0;
            return;
        }

        ApplyLcdContentRows(isLandscape: false);
        var visibleScientificRows = ViewModel.IsPortraitScientificMode ? 2 : 0;
        var visibleButtonRows = 1 + visibleScientificRows + PortraitKeypadButtonRows;
        var visibleGaps = visibleButtonRows;
        var portraitGap = ViewModel.PortraitGap;
        var portraitDisplayHeight = ViewModel.PortraitDisplayHeight;
        var contentHeight = GetPortraitContentHeight();
        if (!IsUsablePortraitContentHeight(contentHeight))
        {
            QueuePortraitRowRefresh();
            return;
        }

        portraitRowRefreshRetries = 0;
        lastStablePortraitContentHeight = Math.Max(lastStablePortraitContentHeight, contentHeight);
        lastAppliedPortraitContentHeight = contentHeight;
        var buttonRowHeight = Math.Max(
            0,
            (contentHeight - portraitDisplayHeight - (visibleGaps * portraitGap)) / visibleButtonRows);
        ViewModel.PortraitButtonRowHeight = buttonRowHeight;

        CalculatorDisplayRow.Height = new GridLength(portraitDisplayHeight);
        CalculatorDisplayGapRow.Height = new GridLength(portraitGap);
        CalculatorToolbarRow.Height = new GridLength(buttonRowHeight);
        CalculatorToolbarGapRow.Height = new GridLength(portraitGap);
        CalculatorScientificRow.Height = ViewModel.IsPortraitScientificMode
            ? new GridLength((2 * buttonRowHeight) + portraitGap)
            : new GridLength(0);
        CalculatorScientificGapRow.Height = ViewModel.IsPortraitScientificMode ? new GridLength(portraitGap) : new GridLength(0);
        CalculatorKeypadRow.Height = new GridLength((PortraitKeypadButtonRows * buttonRowHeight) + ((PortraitKeypadButtonRows - 1) * portraitGap));
        ApplyPortraitButtonRowHeights(buttonRowHeight, portraitGap);
        DisplayPanel.HeightRequest = portraitDisplayHeight;
        DisplayPanel.TranslationY = 0;
    }

    private void ApplyLcdContentRows(bool isLandscape)
    {
        if (LcdContent.RowDefinitions.Count < 4)
        {
            return;
        }

        if (isLandscape)
        {
            LcdContent.RowDefinitions[0].Height = new GridLength(1, GridUnitType.Star);
            LcdContent.RowDefinitions[1].Height = new GridLength(ViewModel.ScaledDividerThickness);
            LcdContent.RowDefinitions[2].Height = new GridLength(1.15, GridUnitType.Star);
            LcdContent.RowDefinitions[3].Height = new GridLength(0);
            return;
        }

        var scale = ViewModel.LcdContentScale;
        LcdContent.RowDefinitions[0].Height = new GridLength(58 * scale);
        LcdContent.RowDefinitions[1].Height = new GridLength(38 * scale);
        LcdContent.RowDefinitions[2].Height = new GridLength(ViewModel.ScaledDividerThickness);
        LcdContent.RowDefinitions[3].Height = new GridLength(1, GridUnitType.Star);
    }

    private bool IsUsablePortraitContentHeight(double contentHeight)
    {
        if (contentHeight <= ViewModel.PortraitDisplayHeight)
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
        var buttonRowHeight = (contentHeight - ViewModel.PortraitDisplayHeight - (visibleGaps * ViewModel.PortraitGap)) / visibleButtonRows;
        return buttonRowHeight >= MinimumPortraitButtonRowHeightDp;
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
            if (portraitRowRefreshRetries++ >= MaxPortraitRowRefreshRetries)
            {
                return;
            }

            ApplyCalculatorContentRows();
        });
    }

    private void ApplyPortraitButtonRowHeights(double buttonRowHeight, double portraitGap)
    {
        if (PortraitScientificPanel.RowDefinitions.Count >= 3)
        {
            PortraitScientificPanel.RowDefinitions[0].Height = new GridLength(buttonRowHeight);
            PortraitScientificPanel.RowDefinitions[1].Height = new GridLength(portraitGap);
            PortraitScientificPanel.RowDefinitions[2].Height = new GridLength(buttonRowHeight);
        }

        for (var i = 0; i < KeypadGrid.RowDefinitions.Count; i++)
        {
            KeypadGrid.RowDefinitions[i].Height = new GridLength(i % 2 == 0 ? buttonRowHeight : portraitGap);
        }
    }

    private void OnCalculatorContentSizeChanged(object? sender, EventArgs e)
    {
        if (ViewModel.IsLandscape)
        {
            return;
        }

        var contentHeight = GetPortraitContentHeight();
        if (contentHeight <= 0 || Math.Abs(contentHeight - lastAppliedPortraitContentHeight) < 0.5)
        {
            return;
        }

        portraitRowRefreshRetries = 0;
        ApplyCalculatorContentRows();
    }

    private double GetPortraitContentHeight()
    {
        var hostHeight = CalculatorContentHost.Height;
        var contentHeight = hostHeight > 0 ? hostHeight : CalculatorContent.Height;
        return contentHeight - PortraitFrameSafetyInsetDp;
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
            or nameof(MainViewModel.PortraitDisplayHeight)
            or nameof(MainViewModel.PortraitGap)
            or nameof(MainViewModel.LandscapeGap)
            or nameof(MainViewModel.LcdContentScale)
            or nameof(MainViewModel.ScaledDividerThickness)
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

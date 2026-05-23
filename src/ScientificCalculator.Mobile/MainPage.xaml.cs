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
        var isLandscape = width > height;
        var isLargeScreen = IsFoldClassViewport(width, height, isLandscape);
        LogSizeBucket(width, height, isLandscape, isLargeScreen);
        ViewModel.SetIsLandscape(isLandscape);
        ViewModel.SetIsLargeScreen(isLargeScreen);
        ApplyFoldLayout(isLandscape, isLargeScreen, width, height);
    }

    private static void LogSizeBucket(double width, double height, bool isLandscape, bool isLargeScreen)
    {
        string bucket;
        if (isLargeScreen)
        {
            bucket = isLandscape ? "FoldLandscape (ratio override)" : "FoldPortrait (ratio override)";
        }
        else if (isLandscape)
        {
            bucket = "CompactLandscape (Display fixed 120dp)";
        }
        else if (height < 720)
        {
            bucket = "CompactSmallPortrait (<720dp; Phase 2 candidate)";
        }
        else if (height < 960)
        {
            bucket = "CompactStandardPortrait (Display fixed 208dp)";
        }
        else
        {
            bucket = "CompactTallPortrait (>=960dp; Phase 2 candidate)";
        }

        System.Diagnostics.Debug.WriteLine(
            $"[SizeBucket] width={width:F0}dp height={height:F0}dp → {bucket}");
    }

    private static bool IsFoldClassViewport(double width, double height, bool isLandscape)
    {
        // Fold portrait can report about 536dp wide; unfolded landscape keeps a taller short edge than phone landscape.
        return isLandscape
            ? width >= 700 && height >= 420
            : width >= 520;
    }

    private void ApplyFoldLayout(bool isLandscape, bool isLargeScreen, double width, double height)
    {
        // Fold-class large screens: explicitly size CalculatorShell + DisplayPanel + KeypadGrid
        // because VSM ratio rows don't reliably stretch the inner Grid when the host cell is much
        // taller than the calculator's intrinsic content height. dp values come from OnSizeAllocated.
        const double FoldVerticalMargin = 100.0; // status bar + nav bar + page padding allowance
        const double FoldDisplayRatio = 0.30;    // LCD takes ~30% of calc column
        const double FoldKeypadRatio = 0.54;     // 6-row keypad takes ~54%
        const double FoldLandscapeDisplayRatio = 0.30;
        const double FoldLandscapeMargin = 40.0;

        // Reset any small-landscape state on entry to a non-small-landscape branch so transitions
        // (Small landscape → Portrait, Small landscape → Fold) clear stale font/height overrides.
        if (!(isLandscape && !isLargeScreen && height < 380.0))
        {
            ExpressionEntry.FontSize = 22;
            LandscapeFunctionPanel.HeightRequest = isLandscape && !isLargeScreen ? 32 : -1;
            if (isLandscape && !isLargeScreen)
            {
                SetLandscapeFunctionButtonsHeight(32);
                SetLandscapeKeypadKeysMinHeight(36);
                LandscapeBasicKeypadGrid.RowSpacing = 6;
                LandscapeScientificKeypadGrid.RowSpacing = 6;
            }
            ViewModel.SetIsCompactSmallLandscape(false);
        }

        if (isLargeScreen && isLandscape)
        {
            SetHostRows("*,*");
            SetHostColumns("*");
            LargeScreenHost.ColumnSpacing = 0;
            LargeScreenHost.RowSpacing = 8;

            Grid.SetRow(CalculatorShell, 0);
            Grid.SetColumn(CalculatorShell, 0);
            CalculatorShell.MaximumWidthRequest = 10000;
            CalculatorShell.WidthRequest = -1;
            CalculatorShell.HorizontalOptions = LayoutOptions.Fill;

            // Fold/tablet landscape: top half = calculator, bottom half = history.
            var calcAvailable = height * 0.5 - FoldLandscapeMargin;
            if (calcAvailable < 200) calcAvailable = 200;
            CalculatorShell.HeightRequest = calcAvailable;
            CalculatorShell.VerticalOptions = LayoutOptions.Fill;
            DisplayPanel.HeightRequest = calcAvailable * FoldLandscapeDisplayRatio;
            DisplayPanel.MaximumHeightRequest = -1;
            DisplayPanel.VerticalOptions = LayoutOptions.Fill;
            KeypadGrid.HeightRequest = -1;
            KeypadGrid.VerticalOptions = LayoutOptions.Fill;

            Grid.SetRow(LargeScreenSidePanel, 1);
            Grid.SetColumn(LargeScreenSidePanel, 0);
            LargeScreenSidePanel.MaximumWidthRequest = 10000;
            LargeScreenSidePanel.HeightRequest = -1;
            LargeScreenSidePanel.IsVisible = true;
            return;
        }

        if (isLargeScreen)
        {
            SetHostRows("*");
            SetHostColumns("*,*");
            LargeScreenHost.ColumnSpacing = 8;
            LargeScreenHost.RowSpacing = 0;

            Grid.SetRow(CalculatorShell, 0);
            Grid.SetColumn(CalculatorShell, 0);
            CalculatorShell.MaximumWidthRequest = 10000;
            CalculatorShell.WidthRequest = -1;
            CalculatorShell.HorizontalOptions = LayoutOptions.Fill;

            // Fold/tablet portrait: left half = calculator. Force CalculatorShell to fill the column
            // and DisplayPanel to a proportional dp value. Other rows (toolbar/memory/keypad) use
            // their VSM-defined * sizing so star distribution divides the remaining space naturally.
            var calcAvailable = height - FoldVerticalMargin;
            if (calcAvailable < 400) calcAvailable = 400;
            CalculatorShell.HeightRequest = calcAvailable;
            CalculatorShell.VerticalOptions = LayoutOptions.Fill;
            DisplayPanel.HeightRequest = calcAvailable * FoldDisplayRatio;
            DisplayPanel.MaximumHeightRequest = -1;
            DisplayPanel.VerticalOptions = LayoutOptions.Fill;
            KeypadGrid.HeightRequest = -1; // let * row distribute naturally
            KeypadGrid.VerticalOptions = LayoutOptions.Fill;

            Grid.SetRow(LargeScreenSidePanel, 0);
            Grid.SetColumn(LargeScreenSidePanel, 1);
            LargeScreenSidePanel.MaximumWidthRequest = 10000;
            LargeScreenSidePanel.HeightRequest = -1;
            LargeScreenSidePanel.IsVisible = true;
            return;
        }

        // Compact mode: explicitly restore the Compact fixed-dp values so transitioning back from
        // a Fold-class screen size does not leave stale large HeightRequests on these elements.
        // Small landscape (height < 380dp) gets proportional compression so no keys/LCD are clipped
        // on narrow phones (Pixel 7a, Redmi 9, Z Fold outer 376dp).
        const double SmallLandscapeThreshold = 380.0;
        bool smallLandscape = isLandscape && height < SmallLandscapeThreshold;

        CalculatorShell.HeightRequest = -1;
        CalculatorShell.VerticalOptions = LayoutOptions.Fill;
        if (isLandscape)
        {
            DisplayPanel.HeightRequest = smallLandscape ? 76 : 96;
            LandscapeFunctionPanel.HeightRequest = smallLandscape ? 24 : 32;
            ExpressionEntry.FontSize = smallLandscape ? 16 : 22;
            SetLandscapeFunctionButtonsHeight(smallLandscape ? 24 : 32);
            SetLandscapeKeypadKeysMinHeight(smallLandscape ? 28 : 36);
            LandscapeBasicKeypadGrid.RowSpacing = smallLandscape ? 4 : 6;
            LandscapeScientificKeypadGrid.RowSpacing = smallLandscape ? 4 : 6;
        }
        else
        {
            DisplayPanel.HeightRequest = 208;
            LandscapeFunctionPanel.HeightRequest = -1;
            ExpressionEntry.FontSize = 22;
        }
        DisplayPanel.MaximumHeightRequest = 280;
        DisplayPanel.VerticalOptions = isLandscape ? LayoutOptions.Fill : LayoutOptions.Start;
        KeypadGrid.HeightRequest = -1;
        KeypadGrid.VerticalOptions = LayoutOptions.Fill;
        ViewModel.SetIsCompactSmallLandscape(smallLandscape);

        SetHostRows("*");
        SetHostColumns(isLandscape ? "*" : "*,0");
        LargeScreenHost.ColumnSpacing = 0;
        LargeScreenHost.RowSpacing = 0;

        Grid.SetRow(CalculatorShell, 0);
        Grid.SetColumn(CalculatorShell, 0);
        CalculatorShell.MaximumWidthRequest = 10000;
        CalculatorShell.WidthRequest = -1;
        CalculatorShell.HorizontalOptions = LayoutOptions.Fill;

        Grid.SetRow(LargeScreenSidePanel, isLandscape ? 1 : 0);
        Grid.SetColumn(LargeScreenSidePanel, isLandscape ? 0 : 1);
        LargeScreenSidePanel.MaximumWidthRequest = isLandscape ? 10000 : 200;
        LargeScreenSidePanel.HeightRequest = -1;
        LargeScreenSidePanel.IsVisible = false;
    }

    private void SetLandscapeFunctionButtonsHeight(double dp)
    {
        foreach (var child in LandscapeBasicFunctionPanel.Children)
        {
            if (child is Button btn)
            {
                btn.HeightRequest = dp;
                btn.MinimumHeightRequest = dp;
            }
        }
    }

    private void SetLandscapeKeypadKeysMinHeight(double dp)
    {
        foreach (var child in LandscapeBasicKeypadGrid.Children)
        {
            if (child is Button btn)
            {
                btn.MinimumHeightRequest = dp;
            }
        }
        foreach (var child in LandscapeScientificTopRows.Children)
        {
            if (child is Button btn)
            {
                btn.MinimumHeightRequest = dp;
            }
        }
        foreach (var child in LandscapeScientificMainRows.Children)
        {
            if (child is Button btn)
            {
                btn.MinimumHeightRequest = dp;
            }
        }
    }

    private void SetHostRows(string rows)
    {
        LargeScreenHost.RowDefinitions.Clear();
        foreach (var row in rows.Split(','))
        {
            LargeScreenHost.RowDefinitions.Add(new RowDefinition { Height = ParseGridLength(row) });
        }
    }

    private void SetHostColumns(string columns)
    {
        LargeScreenHost.ColumnDefinitions.Clear();
        foreach (var column in columns.Split(','))
        {
            LargeScreenHost.ColumnDefinitions.Add(new ColumnDefinition { Width = ParseGridLength(column) });
        }
    }

    private static GridLength ParseGridLength(string value)
    {
        return value.Trim() == "*"
            ? GridLength.Star
            : new GridLength(double.Parse(value, System.Globalization.CultureInfo.InvariantCulture));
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

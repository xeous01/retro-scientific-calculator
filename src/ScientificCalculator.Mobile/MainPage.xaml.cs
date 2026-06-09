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
    private bool lcdContentRefreshQueued;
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

#if WINDOWS
    public void PrepareForPreviewCapture()
    {
        ViewModel.EndExpressionEditing();
        ExpressionEntry.Unfocus();
    }
#endif

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        ViewModel.SetViewportSize(width, height);
        ApplyCalculatorContentRows();
        QueueLcdContentRefresh();
    }

    private void ApplyCalculatorContentRows()
    {
        ApplyShellPaddings();
        if (ViewModel.IsLandscape)
        {
            ViewModel.PortraitButtonRowHeight = 0;
            ApplyLcdContentRows(isLandscape: true);
            ApplyLandscapeButtonRowGaps();
            ApplyLandscapeColumnGaps();
            QueueLandscapeGapRefresh();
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
        ApplyPortraitColumnGaps();
        var visibleScientificRows = ViewModel.IsPortraitScientificMode ? 2 : 0;
        var visibleButtonRows = 1 + visibleScientificRows + PortraitKeypadButtonRows;
        var portraitLcdToFirstGap = ViewModel.PortraitKeypadRowGap;
        var portraitRowCGap = ViewModel.PortraitKeypadRowGap;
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
            (contentHeight - portraitDisplayHeight - portraitLcdToFirstGap - ((visibleButtonRows - 1) * portraitRowCGap)) / visibleButtonRows);
        ViewModel.PortraitButtonRowHeight = buttonRowHeight;

        CalculatorDisplayRow.Height = new GridLength(portraitDisplayHeight);
        CalculatorDisplayGapRow.Height = new GridLength(portraitLcdToFirstGap);
        CalculatorToolbarRow.Height = new GridLength(buttonRowHeight);
        CalculatorToolbarGapRow.Height = new GridLength(portraitRowCGap);
        CalculatorScientificRow.Height = ViewModel.IsPortraitScientificMode
            ? new GridLength((2 * buttonRowHeight) + portraitRowCGap)
            : new GridLength(0);
        CalculatorScientificGapRow.Height = ViewModel.IsPortraitScientificMode ? new GridLength(portraitRowCGap) : new GridLength(0);
        CalculatorKeypadRow.Height = new GridLength((PortraitKeypadButtonRows * buttonRowHeight) + ((PortraitKeypadButtonRows - 1) * portraitRowCGap));
        ApplyPortraitButtonRowHeights(buttonRowHeight, portraitRowCGap);
        DisplayPanel.HeightRequest = portraitDisplayHeight;
        DisplayPanel.TranslationY = 0;
    }

    private void ApplyShellPaddings()
    {
        // 외곽 셸 → LCD 사이 frame band inset(셸 padding, LCD 베젤 padding)을 stroke처럼 ScaleUniform 등방
        // 스케일한다. 고정 dp면 작은 기기에서 띠가 비례적으로 두꺼워 보인다. ViewModel은 Microsoft.Maui.Thickness를
        // 못 쓰므로(테스트 net9.0 빌드) 여기 코드비하인드(android)에서 적용한다. 가로=세로 동일 폭(등방).
        var u = ViewModel.ScaleUniform;
        CalculatorShell.Padding = new Thickness(S22UltraSizing.OuterShellPaddingDp * u);
        InnerShell.Padding = new Thickness(S22UltraSizing.InnerShellPaddingDp * u);
        DisplayPanel.Padding = new Thickness(S22UltraSizing.DisplayFramePaddingDp * u);
    }

    private void ApplyLcdContentRows(bool isLandscape)
    {
        if (LcdContent.RowDefinitions.Count < 4 && !isLandscape)
        {
            return;
        }

        // 미니히스토리 행 높이를 폰트와 같은 LcdContentScale 배율로 스케일한다. XAML 고정 16dp 행이면
        // 큰/고밀도 화면(ScaleUniform>1)에서 스케일된 폰트가 행을 넘쳐 텍스트 하단이 잘린다(s24 등).
        if (MiniHistoryGrid.RowDefinitions.Count >= 3)
        {
            var miniRow = new GridLength(S22UltraSizing.LcdMiniHistoryRowHeightDp * ViewModel.LcdContentScale);
            MiniHistoryGrid.RowDefinitions[0].Height = miniRow;
            MiniHistoryGrid.RowDefinitions[1].Height = miniRow;
            MiniHistoryGrid.RowDefinitions[2].Height = miniRow;
        }

        ApplyLcdGlassVerticalScale(isLandscape);

        if (isLandscape)
        {
            MiniHistoryGrid.Margin = new Thickness(0, 0, 48 * ViewModel.Scale.ScaleX, 0);
            ApplyLcdResultPadding(isLandscape: true);
            LcdResultLabel.Margin = GetCompactStandardLandscapeResultMargin();
            LcdResultLabel.TranslationY = S22UltraSizing.LandscapeLcdResultTranslationYDp
                + ViewModel.LcdResultVerticalPositionCorrection;
            if (LcdContent.RowDefinitions.Count >= 3)
            {
                LcdContent.RowDefinitions[0].Height = new GridLength(GetLandscapeLcdTopWeight(), GridUnitType.Star);
                LcdContent.RowDefinitions[1].Height = new GridLength(ViewModel.ScaledDividerThickness);
                LcdContent.RowDefinitions[2].Height = new GridLength(GetLandscapeLcdResultWeight(), GridUnitType.Star);
                if (LcdContent.RowDefinitions.Count > 3)
                {
                    LcdContent.RowDefinitions[3].Height = new GridLength(0);
                }
            }
            return;
        }

        var scale = ViewModel.LcdContentScale;
        MiniHistoryGrid.Margin = new Thickness(
            0,
            S22UltraSizing.PortraitLcdMiniHistoryOffsetYDp * scale,
            48 * ViewModel.Scale.ScaleX,
            0);
        ApplyLcdResultPadding(isLandscape: false);
        LcdResultLabel.Margin = new Thickness(0);
        LcdResultLabel.TranslationY = S22UltraSizing.PortraitLcdResultTranslationYDp
            + ViewModel.LcdResultVerticalPositionCorrection
            + GetPortraitResultTranslationYOffsetDp();
        LcdContent.RowDefinitions[0].Height = new GridLength((S22UltraSizing.PortraitLcdMiniHistoryAreaHeightDp + GetPortraitResultTopOffsetDp()) * scale);
        LcdContent.RowDefinitions[1].Height = new GridLength(S22UltraSizing.PortraitLcdExpressionRowHeightDp * scale);
        LcdContent.RowDefinitions[2].Height = new GridLength(ViewModel.ScaledDividerThickness);
        LcdContent.RowDefinitions[3].Height = new GridLength(1, GridUnitType.Star);
    }

    private double GetPortraitResultTopOffsetDp()
    {
        if (IsCompactStandard20By9Scale())
        {
            return 0.8;
        }

        return 0.0;
    }

    private double GetPortraitResultTranslationYOffsetDp()
    {
        if (IsTall21By9WidePortraitScale())
        {
            return 1.6;
        }

        if (IsTallNarrowFoldPortraitScale())
        {
            return 0.9;
        }

        return 0.0;
    }

    private Thickness GetCompactStandardLandscapeResultMargin()
        => IsCompactStandard20By9Scale()
            ? new Thickness(0, -1, 0, 1)
            : new Thickness(0);

    private double GetLandscapeLcdTopWeight()
        => IsTabletLandscapeScale()
            ? S22UltraSizing.TabletLandscapeLcdTopWeight
            : S22UltraSizing.LandscapeLcdTopWeight;

    private double GetLandscapeLcdResultWeight()
        => IsTabletLandscapeScale()
            ? S22UltraSizing.TabletLandscapeLcdResultWeight
            : S22UltraSizing.LandscapeLcdResultWeight;

    private bool IsTabletLandscapeScale()
        => ViewModel.IsLandscape && ViewModel.Scale.ScaleX > 1.5 && ViewModel.Scale.ScaleY > 1.5;

    private bool IsCompactStandard20By9Scale()
    {
        if (ViewModel.Scale.ScreenWidthDp <= 0)
        {
            return false;
        }

        var screenAspect = ViewModel.Scale.ScreenHeightDp / ViewModel.Scale.ScreenWidthDp;
        return !IsS22NearScale()
           && screenAspect <= 2.25
           && ViewModel.Scale.ScaleX >= 0.86
           && ViewModel.Scale.ScaleX <= 0.92
           && ViewModel.Scale.ScaleY >= 0.86
           && ViewModel.Scale.ScaleY <= 0.94;
    }

    private bool IsTall21By9WidePortraitScale()
    {
        if (ViewModel.IsLandscape || ViewModel.Scale.ScreenWidthDp <= 0)
        {
            return false;
        }

        var screenAspect = ViewModel.Scale.ScreenHeightDp / ViewModel.Scale.ScreenWidthDp;
        return ViewModel.Scale.ScreenWidthDp >= 390
            && screenAspect >= 2.05
            && screenAspect <= 2.30;
    }

    private bool IsTallNarrowFoldPortraitScale()
    {
        if (ViewModel.IsLandscape || ViewModel.Scale.ScreenWidthDp <= 0)
        {
            return false;
        }

        var screenAspect = ViewModel.Scale.ScreenHeightDp / ViewModel.Scale.ScreenWidthDp;
        return ViewModel.Scale.ScreenWidthDp < 390
            && screenAspect >= 2.05
            && screenAspect <= 2.30;
    }

    private void ApplyLcdGlassVerticalScale(bool isLandscape)
    {
        var scaleY = GetLcdGlassVerticalScale();
        var baseTop = isLandscape
            ? S22UltraSizing.LandscapeDisplayGlassPaddingTopDp
            : S22UltraSizing.PortraitDisplayGlassPaddingTopDp;
        var top = (baseTop * scaleY)
            + ViewModel.LcdGlassVerticalPositionCorrection;
        var bottom = S22UltraSizing.DisplayGlassPaddingBottomDp * scaleY;

        // S22 current captures must keep the exact baseline glass spacing; non-S22 screens scale this spacing
        // so the LCD horizontal divider and result digits follow the same y proportions.
        DisplayGlass.Padding = new Thickness(10, Math.Max(0, top), 10, bottom);
        LcdContent.RowSpacing = S22UltraSizing.LcdContentRowSpacingDp * scaleY;
    }

    private void ApplyLcdResultPadding(bool isLandscape)
    {
        var scaleX = GetLcdGlassHorizontalScale();
        var scaleY = GetLcdGlassVerticalScale();
        var top = (isLandscape ? 6.0 : 8.0) * scaleY;
        var right = 8.0 * scaleX;
        LcdResultLabel.Padding = new Thickness(0, Math.Max(0, top), Math.Max(0, right), 0);
    }

    private double GetLcdGlassHorizontalScale()
    {
        if (IsS22NearScale())
        {
            return 1.0;
        }

        return ViewModel.Scale.ScaleX;
    }

    private double GetLcdGlassVerticalScale()
    {
        if (IsS22NearScale())
        {
            return 1.0;
        }

        return ViewModel.Scale.ScaleY;
    }

    private bool IsS22NearScale()
        => Math.Abs(ViewModel.Scale.ScaleX - 1.0) <= S22UltraSizing.S22NearScaleToleranceX
           && Math.Abs(ViewModel.Scale.ScaleY - 1.0) <= S22UltraSizing.S22NearScaleToleranceY;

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
        var buttonRowHeight = (contentHeight - ViewModel.PortraitDisplayHeight - ViewModel.PortraitKeypadRowGap - ((visibleButtonRows - 1) * ViewModel.PortraitKeypadRowGap)) / visibleButtonRows;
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

    private void QueueLcdContentRefresh()
    {
        if (lcdContentRefreshQueued)
        {
            return;
        }

        lcdContentRefreshQueued = true;
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(60), () =>
        {
            lcdContentRefreshQueued = false;
            ApplyCalculatorContentRows();
        });

        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(240), () =>
        {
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

    private void ApplyLandscapeButtonRowGaps()
    {
        var landscapeGap = ViewModel.LandscapeKeypadRowGap;
        ApplyEvenGapRows(LandscapeBasicKeypadGrid, landscapeGap, firstGapIndex: 2);
        ApplyEvenGapRows(LandscapeScientificKeypadGrid, landscapeGap, firstGapIndex: 2);
        ApplyOddGapRows(LandscapeScientificTopRows, landscapeGap);
        ApplyOddGapRows(LandscapeScientificMainRows, landscapeGap);

        ApplyLandscapeKeypadStart(LandscapeBasicKeypadGrid);
        ApplyLandscapeKeypadStart(LandscapeScientificKeypadGrid);
    }

    private void QueueLandscapeGapRefresh()
    {
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(60), () =>
        {
            if (!ViewModel.IsLandscape)
            {
                return;
            }

            ApplyLandscapeButtonRowGaps();
            ApplyLandscapeColumnGaps();
        });
    }

    private void ApplyLandscapeKeypadStart(Grid grid)
    {
        Grid.SetRow(grid, 1);
        Grid.SetRowSpan(grid, 6);
        grid.Margin = new Thickness(0, ViewModel.LandscapeAGap, 0, 0);
    }

    private void ApplyPortraitColumnGaps()
    {
        var portraitGap = ViewModel.PortraitKeypadColumnGap;
        ToolbarPanel.ColumnSpacing = portraitGap;
        PortraitScientificPanel.ColumnSpacing = portraitGap;
        KeypadGrid.ColumnSpacing = portraitGap;
    }

    private void ApplyLandscapeColumnGaps()
    {
        var landscapeGap = ViewModel.LandscapeKeypadColumnGap;
        LandscapeBasicKeypadGrid.ColumnSpacing = landscapeGap;
        LandscapeScientificKeypadGrid.ColumnSpacing = landscapeGap;
        LandscapeScientificTopRows.ColumnSpacing = landscapeGap;
        LandscapeScientificMainRows.ColumnSpacing = landscapeGap;
    }

    private static void ApplyEvenGapRows(Grid grid, double gap, int firstGapIndex)
    {
        for (var i = firstGapIndex; i < grid.RowDefinitions.Count; i += 2)
        {
            grid.RowDefinitions[i].Height = new GridLength(gap);
        }
    }

    private static void ApplyOddGapRows(Grid grid, double gap)
    {
        for (var i = 1; i < grid.RowDefinitions.Count; i += 2)
        {
            grid.RowDefinitions[i].Height = new GridLength(gap);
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
            or nameof(MainViewModel.IsLargeLandscape)
            or nameof(MainViewModel.PortraitToolbarHeight)
            or nameof(MainViewModel.PortraitDisplayHeight)
            or nameof(MainViewModel.PortraitGap)
            or nameof(MainViewModel.PortraitAGap)
            or nameof(MainViewModel.LandscapeAGap)
            or nameof(MainViewModel.LandscapeGap)
            or nameof(MainViewModel.LcdContentScale)
            or nameof(MainViewModel.ScaledDividerThickness)
            or nameof(MainViewModel.LandscapeDisplayHeight))
        {
            ApplyCalculatorContentRows();
            QueueLcdContentRefresh();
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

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
    private static readonly TimeSpan DeferredHistoryLoadDelay = TimeSpan.FromMilliseconds(1200);
    private static readonly TimeSpan DeferredCoachmarkDelay = TimeSpan.FromMilliseconds(2500);

    private MainViewModel ViewModel => (MainViewModel)BindingContext;
    private HistoryOverlayView? historyOverlay;
    private CoachmarkOverlayView? coachmarkOverlay;
    private bool historyLoadScheduled;
    private bool coachmarkShowScheduled;
    private bool showCoachmarkAfterFirstRender;
    private bool firstSizeAllocatedTraced;
    private bool deferredPanelsDetached;
    private int landscapeFunctionPanelIndex;
    private int portraitScientificPanelIndex;
    private int landscapeBasicKeypadGridIndex;
    private int landscapeScientificKeypadGridIndex;
    private bool portraitRowRefreshQueued;
    private bool suppressViewportLayoutRefresh;
    private int portraitRowRefreshRetries;
    private double lastAllocatedViewportHeight;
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
        : this(ResolveMainViewModel())
    {
    }

    internal MainPage(MainViewModel viewModel)
    {
        StartupTrace.Mark("MainPage:ctor:start");
        InitializeComponent();
        StartupTrace.Mark("MainPage:InitializeComponent:done");
        BindingContext = viewModel;
        StartupTrace.Mark("MainPage:BindingContext:done");
        ViewModel.PropertyChanged += OnViewModelPropertyChanged;
        CalculatorContentHost.SizeChanged += OnCalculatorContentSizeChanged;
        showCoachmarkAfterFirstRender = !Preferences.Default.Get(CoachmarkDismissedKey, false);
        ViewModel.ConfigureCoachmark(
            initiallyVisible: false,
            onDismissed: () =>
            {
                showCoachmarkAfterFirstRender = false;
                Preferences.Default.Set(CoachmarkDismissedKey, true);
            });
        ApplyLegacyAndroidFirstDrawTrim();
        DetachDeferredPanelsForFirstPortraitFrame();
        StartupTrace.Mark("MainPage:ctor:end");
    }

    private static MainViewModel ResolveMainViewModel()
    {
        return Application.Current?.Handler?.MauiContext?.Services.GetService<MainViewModel>()
            ?? throw new InvalidOperationException("MainViewModel is not registered in the MAUI service provider.");
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        StartupTrace.Mark("MainPage:OnAppearing");
        ScheduleDeferredCoachmark();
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
        lastAllocatedViewportHeight = height;
        if (!firstSizeAllocatedTraced && width > 0 && height > 0)
        {
            firstSizeAllocatedTraced = true;
            StartupTrace.Mark($"MainPage:OnSizeAllocated:first:{width:0}x{height:0}");
        }

        suppressViewportLayoutRefresh = true;
        try
        {
            ViewModel.SetViewportSize(width, height);
        }
        finally
        {
            suppressViewportLayoutRefresh = false;
        }

        ApplyCalculatorContentRows();
    }

    private void ApplyCalculatorContentRows()
    {
        EnsureDeferredPanelsAttachedForCurrentMode();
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
        ApplyLcdStatusStripLayout(isLandscape);
        LcdDivider.TranslationY = !isLandscape && ViewModel.UsesTabletPortraitResultPositionCorrection
            ? S22UltraSizing.TabletPortraitLcdDividerTranslationYDp
            : 0.0;

        if (isLandscape)
        {
            MiniHistoryGrid.Margin = new Thickness(0, 0, GetMiniHistoryRightInset(), 0);
            ApplyLcdResultPadding(isLandscape: true);
            LcdResultLabel.Margin = GetCompactStandardLandscapeResultMargin();
            // 가로도 결과 숫자 우측 끝을 가로바 우측 끝에 맞춘다(세로와 동일 규칙).
            LcdResultLabel.TranslationX = GetResultRightFlushTranslationX();
            // 가로도 수직 중앙은 TranslationY가 소유한다. 폰트 디센더 패치 전에는 음수 TranslationY가
            // 라인박스 밖에 그려지던 꼬리를 잘라 비대칭 패딩으로 우회했지만(2026-06-11), 패치 후에는
            // 꼬리가 라인박스 안에 있어 번역이 클립과 분리될 수 없다(뷰와 함께 이동).
            LcdResultLabel.TranslationY = GetResultInkCenterTranslationY()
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
            GetMiniHistoryRightInset(),
            0);
        ApplyLcdResultPadding(isLandscape: false);
        LcdResultLabel.Margin = new Thickness(0);
        // 세로도 결과 숫자 우측 끝을 가로바 우측 끝에 맞춘다(모든 기종 공통).
        LcdResultLabel.TranslationX = GetResultRightFlushTranslationX();
        // 결과 ink 수직 중심을 가로바 하단~LCD 하단 구간 중점에 맞춘다(VerticalTextAlignment=Center + ink 보정).
        LcdResultLabel.TranslationY = GetResultInkCenterTranslationY()
            + ViewModel.LcdResultVerticalPositionCorrection;
        LcdContent.RowDefinitions[0].Height = new GridLength((S22UltraSizing.PortraitLcdMiniHistoryAreaHeightDp + GetPortraitResultTopOffsetDp()) * scale);
        LcdContent.RowDefinitions[1].Height = new GridLength(S22UltraSizing.PortraitLcdExpressionRowHeightDp * scale);
        LcdContent.RowDefinitions[2].Height = new GridLength(ViewModel.ScaledDividerThickness);
        LcdContent.RowDefinitions[3].Height = new GridLength(1, GridUnitType.Star);
    }

    private double GetMiniHistoryRightInset()
    {
        var baseInset = 48 * ViewModel.Scale.ScaleX;
        if (!ViewModel.HasMemoryRegister)
        {
            return baseInset;
        }

        var memoryTextWidth = ViewModel.MemoryIndicatorText.Length * ViewModel.LcdMiniHistoryFontSize * 0.7;
        var memoryInset = memoryTextWidth + (12 * ViewModel.Scale.ScaleX);
        return Math.Max(baseInset, memoryInset);
    }

    private void ApplyLcdStatusStripLayout(bool isLandscape)
    {
        LcdStatusStrip.RowDefinitions.Clear();
        LcdStatusStrip.ColumnDefinitions.Clear();
        var rowHeight = GetLcdStatusStripRowHeight();

        if (isLandscape)
        {
            LcdStatusStrip.RowDefinitions.Add(new RowDefinition(new GridLength(rowHeight)));
            LcdStatusStrip.RowDefinitions.Add(new RowDefinition(new GridLength(rowHeight)));
            LcdStatusStrip.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
            LcdStatusStrip.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            Grid.SetRow(LcdMemoryIndicator, 1);
            Grid.SetColumn(LcdMemoryIndicator, 1);
            LcdMemoryIndicator.HorizontalTextAlignment = TextAlignment.End;
            LcdMemoryIndicator.TranslationY = -2;
            Grid.SetRow(LcdAngleIndicator, 0);
            Grid.SetColumn(LcdAngleIndicator, 1);
            return;
        }

        LcdStatusStrip.RowDefinitions.Add(new RowDefinition(new GridLength(rowHeight)));
        LcdStatusStrip.RowDefinitions.Add(new RowDefinition(new GridLength(rowHeight)));
        LcdStatusStrip.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
        LcdStatusStrip.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        Grid.SetRow(LcdAngleIndicator, 0);
        Grid.SetColumn(LcdAngleIndicator, 1);
        Grid.SetRow(LcdMemoryIndicator, 1);
        Grid.SetColumn(LcdMemoryIndicator, 1);
        LcdMemoryIndicator.HorizontalTextAlignment = TextAlignment.End;
        LcdMemoryIndicator.TranslationY = 0;
    }

    private double GetLcdStatusStripRowHeight()
    {
        return Math.Max(16, S22UltraSizing.LcdMiniHistoryRowHeightDp * ViewModel.LcdContentScale);
    }

    private double GetPortraitResultTopOffsetDp()
    {
        if (IsCompactStandard20By9Scale())
        {
            return 0.8;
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
        // 결과 우측 패딩 0: 결과 숫자 우측 끝을 가로바 우측 끝에 맞춘다(베어링은 GetResultRightFlushTranslationX로 보정).
        // 세로: 상하 패딩 대칭(폰트 비례) — 콤마 descender 여유 + VerticalOptions=Center 중앙 정렬 유지.
        // 가로: 같은 총 패딩을 비대칭(top 축소/bottom 확대)으로 나눠 ink를 위로 올린다. 이전에는 음수
        // TranslationY로 라벨을 위로 끌어올렸는데, 일부 기종(pixel_8/xperia/flagship 등)에서 텍스트 클립
        // 경계가 함께 위로 끌려가 콤마 꼬리가 점으로 잘렸다(2026-06-11 가로 클러스터). 패딩 방식은
        // 박스(자연 측정 높이)와 클립 경계를 움직이지 않고 텍스트만 박스 안에서 위로 이동시키므로
        // 꼬리 아래 여유가 basePad+shift로 오히려 커진다. 명시 HeightRequest/Fill은 이 라벨의 커스텀
        // 매퍼(includeFontPadding=false)와 충돌해 숫자 절반이 잘리므로 금지(2026-06-11 실패 실험).
        // 콤마 꼬리/하단 AA 여유는 이제 폰트 디센더(0.24em 패치, SegClassic RSC)가 라인박스 차원에서
        // 보장한다 — 패딩으로 꼬리를 보호하던 시절(0.33em)의 큰 패딩은 좁은 가로 셀에서 라벨 압축을
        // 일으켰으므로 AA 여백만 남긴다. 가로 비대칭 패딩(top−shift/bottom+shift)도 폰트 패치로 역할이
        // 끝나 대칭으로 환원한다(수직 중앙은 TranslationY가 단독 소유).
        _ = isLandscape;
        var fontSize = Math.Max(1.0, ViewModel.DisplayFontSize);
        var basePad = S22UltraSizing.ResultVerticalPaddingRatio * fontSize;
        var topPad = basePad;
        var bottomPad = basePad;
        if (!isLandscape && ViewModel.UsesTabletPortraitResultPositionCorrection)
        {
            topPad = Math.Max(0, basePad - S22UltraSizing.TabletPortraitLcdResultPaddingShiftDp);
            bottomPad = basePad + S22UltraSizing.TabletPortraitLcdResultPaddingShiftDp;
        }

        LcdResultLabel.Padding = new Thickness(0, Math.Max(0, topPad), 0, Math.Max(0, bottomPad));
    }

    // 결과 숫자 ink 우측 끝을 가로바(LcdDivider) 우측 끝에 맞추기 위한 우측 TranslationX(dp).
    // 우측 패딩 0이면 결과 텍스트 박스 우측이 가로바 우측 끝과 같아지므로, 남는 글리프 우측 베어링
    // (폰트 크기 비례)만 보정한다. 세로/가로·모든 기종 공통. 폰트 크기가 0/미설정이면 보정하지 않는다.
    private double GetResultRightFlushTranslationX()
    {
        var fontSize = ViewModel.DisplayFontSize;
        if (fontSize <= 0)
        {
            return 0.0;
        }

        // 베어링만큼 우측으로 밀되, 클립 경계에 정확히 붙지 않게 안전 여백만큼 덜 민다.
        // 저밀도(mdpi급, density < 1.5)에서는 우측 밀기를 끈다: 베어링 비율(0.104)은 S22 420dpi
        // 캘리브레이션이라 1dp=1px 단위인 mdpi 렌더(AA 포함)에서는 과소 추정되어, 안전여백을 1~2px
        // 늘려도 ink가 경계에 flush로 잘렸다(2026-06-12 legacy_mdpi 실측: 여유 0px 불변). 밀지 않으면
        // ink는 베어링(~2.6px)만큼만 안쪽이라 시각상 여전히 가로바 끝 정렬이고 잘림이 없다.
        var density = DeviceDisplay.Current.MainDisplayInfo.Density;
        if (density > 0 && density < S22UltraSizing.ResultRightFlushMinDensity)
        {
            // 가로는 밀기를 꺼도 자연 렌더가 경계에 flush(소형 폰트 힌팅에서 우측 베어링 0)라
            // 음수 인셋으로 안쪽으로 당긴다. 세로는 끄기만으로 여유가 확보된다(2026-06-12 실측).
            return ViewModel.IsLandscape
                ? -S22UltraSizing.ResultRightFlushLowDensityLandscapeInsetDp
                : 0.0;
        }

        return Math.Max(0.0, (S22UltraSizing.ResultGlyphRightBearingRatio * fontSize) - S22UltraSizing.ResultRightFlushSafetyDp);
    }

    // 결과 ink(폰트 상부 ~ 콤마 하단)의 수직 중심을 가로바 하단~LCD 하단 구간 중점에 맞추기 위한
    // TranslationY(dp). 결과 셀이 그 구간이고 VerticalTextAlignment=Center면 text-box 중심이 셀 중앙에
    // 오지만, 콤마 하강분/digit 상승분 비대칭 때문에 ink 중심이 라인박스 중심보다 약간 아래에 있다.
    // 그 차이를 폰트 비례로 보정한다. 양수면 아래로. 세로/가로·모든 기종 공통.
    private double GetResultInkCenterTranslationY()
    {
        // 대칭 패딩 + VerticalOptions=Center로 라벨을 셀 중앙에 둔 뒤, ink 중심을 [가로바 하단, 글래스 창
        // 안쪽 하단] 중점에 맞추기 위한 보정(음수=위로). 잔차의 주성분(라인박스 leading + 콤마 꼬리)이
        // 폰트 비례라 방향별 ratio × DisplayFontSize로 둔다. 폰트가 큰 기종(tab_s9 가로 ×1.25 등)에서
        // 보정이 자동으로 커진다.
        var fontSize = ViewModel.DisplayFontSize;
        if (fontSize <= 0)
        {
            return 0.0;
        }

        var ratio = ViewModel.IsLandscape
            ? S22UltraSizing.ResultInkCenterCorrectionRatioLandscape
            : S22UltraSizing.ResultInkCenterCorrectionRatioPortrait;
        return ratio * fontSize;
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
        var contentHeight = hostHeight > 0
            ? hostHeight
            : GetEstimatedPortraitContentHostHeight();
        return contentHeight - PortraitFrameSafetyInsetDp;
    }

    private double GetEstimatedPortraitContentHostHeight()
    {
        if (CalculatorContent.Height > 0)
        {
            return CalculatorContent.Height;
        }

        if (lastAllocatedViewportHeight <= 0)
        {
            return 0;
        }

        var frameInset =
            CalculatorShell.Padding.Top
            + CalculatorShell.Padding.Bottom
            + InnerShell.Padding.Top
            + InnerShell.Padding.Bottom
            + (CalculatorShell.StrokeThickness * 2)
            + (InnerShell.StrokeThickness * 2);
        return Math.Max(0, lastAllocatedViewportHeight - frameInset);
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
            or nameof(MainViewModel.LandscapeDisplayHeight)
            or nameof(MainViewModel.HasMemoryRegister)
            or nameof(MainViewModel.MemoryIndicatorText))
        {
            if (suppressViewportLayoutRefresh)
            {
                return;
            }

            ApplyCalculatorContentRows();
        }
    }

    private void DetachDeferredPanelsForFirstPortraitFrame()
    {
        if (deferredPanelsDetached || ViewModel.IsLandscape || ViewModel.IsPortraitScientificMode)
        {
            return;
        }

        landscapeFunctionPanelIndex = CalculatorContent.Children.IndexOf(LandscapeFunctionPanel);
        portraitScientificPanelIndex = CalculatorContent.Children.IndexOf(PortraitScientificPanel);
        landscapeBasicKeypadGridIndex = CalculatorContent.Children.IndexOf(LandscapeBasicKeypadGrid);
        landscapeScientificKeypadGridIndex = CalculatorContent.Children.IndexOf(LandscapeScientificKeypadGrid);

        CalculatorContent.Children.Remove(LandscapeScientificKeypadGrid);
        CalculatorContent.Children.Remove(LandscapeBasicKeypadGrid);
        CalculatorContent.Children.Remove(PortraitScientificPanel);
        CalculatorContent.Children.Remove(LandscapeFunctionPanel);
        deferredPanelsDetached = true;
    }

    private void EnsureDeferredPanelsAttachedForCurrentMode()
    {
        if (!deferredPanelsDetached)
        {
            return;
        }

        if (ViewModel.IsLandscape)
        {
            AttachDeferredPanel(LandscapeFunctionPanel, landscapeFunctionPanelIndex);
            AttachDeferredPanel(PortraitScientificPanel, portraitScientificPanelIndex);
            AttachDeferredPanel(LandscapeBasicKeypadGrid, landscapeBasicKeypadGridIndex);
            AttachDeferredPanel(LandscapeScientificKeypadGrid, landscapeScientificKeypadGridIndex);
            deferredPanelsDetached = false;
            return;
        }

        if (ViewModel.IsPortraitScientificMode)
        {
            AttachDeferredPanel(LandscapeFunctionPanel, landscapeFunctionPanelIndex);
            AttachDeferredPanel(PortraitScientificPanel, portraitScientificPanelIndex);
            AttachDeferredPanel(LandscapeBasicKeypadGrid, landscapeBasicKeypadGridIndex);
            AttachDeferredPanel(LandscapeScientificKeypadGrid, landscapeScientificKeypadGridIndex);
            deferredPanelsDetached = false;
        }
    }

    private void AttachDeferredPanel(IView panel, int originalIndex)
    {
        if (CalculatorContent.Children.Contains(panel))
        {
            return;
        }

        var insertIndex = Math.Clamp(originalIndex, 0, CalculatorContent.Children.Count);
        CalculatorContent.Children.Insert(insertIndex, panel);
    }

    private void ApplyLegacyAndroidFirstDrawTrim()
    {
        if (UseFirstDrawDecorations)
        {
            return;
        }

        CalculatorContentHost.Children.Remove(ShellTextureGrid);
        LcdResultLabel.Shadow = null!;
    }

    private static bool UseFirstDrawDecorations =>
        !OperatingSystem.IsAndroid() || OperatingSystem.IsAndroidVersionAtLeast(29);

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
        Dispatcher.DispatchDelayed(DeferredHistoryLoadDelay, () =>
        {
            _ = ViewModel.LoadHistoryAsync();
        });
    }

    private void ScheduleDeferredCoachmark()
    {
        if (!showCoachmarkAfterFirstRender || coachmarkShowScheduled)
        {
            return;
        }

        coachmarkShowScheduled = true;
        Dispatcher.DispatchDelayed(DeferredCoachmarkDelay, () =>
        {
            if (showCoachmarkAfterFirstRender && !ViewModel.IsCoachmarkVisible)
            {
                ViewModel.IsCoachmarkVisible = true;
            }
        });
    }
}

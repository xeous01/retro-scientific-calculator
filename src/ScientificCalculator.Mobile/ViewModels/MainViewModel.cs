using Calculator.Core;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Graphics;
using ScientificCalculator.Mobile.Services;
using System.Collections.ObjectModel;
using System.Globalization;

namespace ScientificCalculator.Mobile.ViewModels;

public interface IMainPageDialogs
{
    Task<bool> ConfirmClearHistoryAsync();

    Task<string?> EditCurrentMemoAsync(string message, string initialValue);

    Task<string?> EditHistoryNoteAsync(StandardHistoryEntry entry);

    Task<string?> PickToolAsync();
}

public sealed partial class MainViewModel : ObservableObject
{
    private const int MiniHistoryLineLimit = 3;
    private const int MiniHistoryCharactersPerLine = 35;
    private static readonly TimeSpan HistoryRefreshInterval = TimeSpan.FromMilliseconds(16);
    private readonly StandardCalculatorEngine calculator;
    private readonly IHistoryRepository historyRepository;
    private readonly IDisplayFormatter displayFormatter;
    private readonly INavigationService navigationService;
    private readonly Func<IMainPageDialogs> dialogsFactory;
    private readonly Func<IClipboardService?> clipboardFactory;
    private readonly Func<IHistoryExportService?> historyExportServiceFactory;
    private readonly Func<IShareService?> shareServiceFactory;
    private readonly IMemoryRegisterStore? memoryRegisterStore;
    private readonly Func<string, string> localize;
    private IMainPageDialogs? dialogs;
    private IClipboardService? clipboard;
    private IHistoryExportService? historyExportService;
    private IShareService? shareService;
    private bool startNewExpressionOnNextInput;
    private DateTimeOffset lastHistoryRefresh = DateTimeOffset.MinValue;
    private string lastValidDisplayText = "0";
    private string miniHistoryLine1 = string.Empty;
    private string miniHistoryLine2 = string.Empty;
    private string miniHistoryLine3 = string.Empty;
    private int toastDismissToken;

    public MainViewModel(
        ICalculatorEngineFactory calculatorEngineFactory,
        IHistoryRepository historyRepository,
        IDisplayFormatter displayFormatter,
        INavigationService navigationService,
        IMainPageDialogs dialogs,
        Func<string, string>? localize = null,
        IClipboardService? clipboard = null,
        IHistoryExportService? historyExportService = null,
        IShareService? shareService = null,
        IMemoryRegisterStore? memoryRegisterStore = null)
    {
        calculator = calculatorEngineFactory.CreateStandardEngine();
        this.historyRepository = historyRepository;
        this.displayFormatter = displayFormatter;
        this.navigationService = navigationService;
        dialogsFactory = () => dialogs;
        clipboardFactory = () => clipboard;
        historyExportServiceFactory = () => historyExportService;
        shareServiceFactory = () => shareService;
        this.memoryRegisterStore = memoryRegisterStore;
        this.localize = localize ?? (key => key);
        Display = "0";
        ScientificModeText = "SCI";
        AngleModeText = "DEG";
        RestoreMemoryRegister();
        ExpandedHistory.CollectionChanged += (_, _) => OnPropertyChanged(nameof(FilteredHistory));
    }

    public MainViewModel(
        ICalculatorEngineFactory calculatorEngineFactory,
        IHistoryRepository historyRepository,
        IDisplayFormatter displayFormatter,
        INavigationService navigationService,
        Func<IMainPageDialogs> dialogsFactory,
        Func<string, string>? localize = null,
        Func<IClipboardService?>? clipboardFactory = null,
        Func<IHistoryExportService?>? historyExportServiceFactory = null,
        Func<IShareService?>? shareServiceFactory = null,
        IMemoryRegisterStore? memoryRegisterStore = null)
    {
        calculator = calculatorEngineFactory.CreateStandardEngine();
        this.historyRepository = historyRepository;
        this.displayFormatter = displayFormatter;
        this.navigationService = navigationService;
        this.dialogsFactory = dialogsFactory;
        this.clipboardFactory = clipboardFactory ?? (() => null);
        this.historyExportServiceFactory = historyExportServiceFactory ?? (() => null);
        this.shareServiceFactory = shareServiceFactory ?? (() => null);
        this.memoryRegisterStore = memoryRegisterStore;
        this.localize = localize ?? (key => key);
        Display = "0";
        ScientificModeText = "SCI";
        AngleModeText = "DEG";
        RestoreMemoryRegister();
        ExpandedHistory.CollectionChanged += (_, _) => OnPropertyChanged(nameof(FilteredHistory));
    }

    private IMainPageDialogs Dialogs => dialogs ??= dialogsFactory();

    private IClipboardService? Clipboard => clipboard ??= clipboardFactory();

    private IHistoryExportService? HistoryExportService => historyExportService ??= historyExportServiceFactory();

    private IShareService? ShareService => shareService ??= shareServiceFactory();

    private void RestoreMemoryRegister()
    {
        if (memoryRegisterStore is null)
        {
            return;
        }

        var snapshot = memoryRegisterStore.Load();
        if (!snapshot.HasValue)
        {
            return;
        }

        calculator.RestoreMemoryRegister(snapshot.ValueText);
        HasMemoryRegister = calculator.HasMemoryRegister;
        OnPropertyChanged(nameof(MemoryIndicatorText));
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMemo))]
    private string currentMemo = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ResultAnnouncement))]
    private string expression = string.Empty;

    [ObservableProperty]
    private int expressionCursorPosition;

    [ObservableProperty]
    private int expressionSelectionLength;

    [ObservableProperty]
    private bool isExpressionEditing;

    [ObservableProperty]
    private int expressionUnfocusRequestTick;

    [ObservableProperty]
    private double viewportWidth;

    [ObservableProperty]
    private double viewportHeight;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ResultAnnouncement))]
    private string display;

    [ObservableProperty]
    private double displayFontSize = 38;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MiniHistoryLine1))]
    [NotifyPropertyChangedFor(nameof(MiniHistoryLine2))]
    [NotifyPropertyChangedFor(nameof(MiniHistoryLine3))]
    private string miniHistoryPreview = string.Empty;

    public string MiniHistoryLine1 => miniHistoryLine1;

    public string MiniHistoryLine2 => miniHistoryLine2;

    public string MiniHistoryLine3 => miniHistoryLine3;

    partial void OnMiniHistoryPreviewChanged(string value)
    {
        var lines = value.Split('\n', MiniHistoryLineLimit + 1, StringSplitOptions.None);
        miniHistoryLine1 = lines.Length > 0 ? lines[0] : string.Empty;
        miniHistoryLine2 = lines.Length > 1 ? lines[1] : string.Empty;
        miniHistoryLine3 = lines.Length > 2 ? lines[2] : string.Empty;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPortraitBasicMode))]
    [NotifyPropertyChangedFor(nameof(IsPortraitScientificMode))]
    [NotifyPropertyChangedFor(nameof(IsLandscapeScientificMode))]
    [NotifyPropertyChangedFor(nameof(IsLandscapeBasicMode))]
    private bool isScientificMode;

    [ObservableProperty]
    private AngleMode angleMode = AngleMode.Degrees;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPortraitBasicMode))]
    [NotifyPropertyChangedFor(nameof(IsPortraitScientificMode))]
    [NotifyPropertyChangedFor(nameof(IsLandscapeScientificMode))]
    [NotifyPropertyChangedFor(nameof(IsLandscapeBasicMode))]
    [NotifyPropertyChangedFor(nameof(IsLargeLandscape))]
    [NotifyPropertyChangedFor(nameof(IsLargePortrait))]
    [NotifyPropertyChangedFor(nameof(LcdGlassVerticalPositionCorrection))]
    [NotifyPropertyChangedFor(nameof(LcdResultVerticalPositionCorrection))]
    private bool isLandscape;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLargeLandscape))]
    [NotifyPropertyChangedFor(nameof(IsLargePortrait))]
    [NotifyPropertyChangedFor(nameof(PortraitKeypadColumnGap))]
    [NotifyPropertyChangedFor(nameof(LandscapeKeypadColumnGap))]
    private bool isLargeScreen;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PortraitToolbarHeight))]
    [NotifyPropertyChangedFor(nameof(PortraitToolbarFontSize))]
    [NotifyPropertyChangedFor(nameof(PortraitToolbarSetFontSize))]
    [NotifyPropertyChangedFor(nameof(LandscapeDisplayHeight))]
    [NotifyPropertyChangedFor(nameof(PortraitAGap))]
    [NotifyPropertyChangedFor(nameof(LandscapeAGap))]
    [NotifyPropertyChangedFor(nameof(LandscapeGap))]
    [NotifyPropertyChangedFor(nameof(PortraitKeypadColumnGap))]
    [NotifyPropertyChangedFor(nameof(PortraitKeypadRowGap))]
    [NotifyPropertyChangedFor(nameof(LandscapeKeypadColumnGap))]
    [NotifyPropertyChangedFor(nameof(LandscapeKeypadRowGap))]
    [NotifyPropertyChangedFor(nameof(LandscapeToolbarHeight))]
    [NotifyPropertyChangedFor(nameof(LandscapeToolbarFontSize))]
    [NotifyPropertyChangedFor(nameof(LandscapeTopFunctionFontSize))]
    [NotifyPropertyChangedFor(nameof(ScaleUniform))]
    [NotifyPropertyChangedFor(nameof(PortraitDisplayHeight))]
    [NotifyPropertyChangedFor(nameof(PortraitGap))]
    [NotifyPropertyChangedFor(nameof(LcdContentScale))]
    [NotifyPropertyChangedFor(nameof(ScaledDividerThickness))]
    [NotifyPropertyChangedFor(nameof(OuterShellStrokeThickness))]
    [NotifyPropertyChangedFor(nameof(InnerShellStrokeThickness))]
    [NotifyPropertyChangedFor(nameof(DisplayFrameStrokeThickness))]
    [NotifyPropertyChangedFor(nameof(DisplayInnerStrokeThickness))]
    [NotifyPropertyChangedFor(nameof(KeyBorderWidth))]
    [NotifyPropertyChangedFor(nameof(ActiveSecondModeBorderWidth))]
    [NotifyPropertyChangedFor(nameof(InactiveSecondModeBorderWidth))]
    [NotifyPropertyChangedFor(nameof(OuterShellCornerRadius))]
    [NotifyPropertyChangedFor(nameof(InnerShellCornerRadius))]
    [NotifyPropertyChangedFor(nameof(DisplayFrameCornerRadius))]
    [NotifyPropertyChangedFor(nameof(DisplayGlassCornerRadius))]
    [NotifyPropertyChangedFor(nameof(KeyCornerRadius))]
    [NotifyPropertyChangedFor(nameof(OuterShadowOffset))]
    [NotifyPropertyChangedFor(nameof(OuterShadowRadius))]
    [NotifyPropertyChangedFor(nameof(DisplayShadowOffset))]
    [NotifyPropertyChangedFor(nameof(DisplayShadowRadius))]
    [NotifyPropertyChangedFor(nameof(KeyShadowOffset))]
    [NotifyPropertyChangedFor(nameof(KeyShadowRadius))]
    [NotifyPropertyChangedFor(nameof(LcdExpressionFontSize))]
    [NotifyPropertyChangedFor(nameof(LcdStatusFontSize))]
    [NotifyPropertyChangedFor(nameof(LcdMiniHistoryFontSize))]
    [NotifyPropertyChangedFor(nameof(LcdToastFontSize))]
    [NotifyPropertyChangedFor(nameof(LcdGlassVerticalPositionCorrection))]
    [NotifyPropertyChangedFor(nameof(LcdResultVerticalPositionCorrection))]
    [NotifyPropertyChangedFor(nameof(KeyNumberFontSize))]
    [NotifyPropertyChangedFor(nameof(KeyOperatorFontSize))]
    [NotifyPropertyChangedFor(nameof(KeyActionFontSize))]
    [NotifyPropertyChangedFor(nameof(PortraitScientificKeyFontSize))]
    [NotifyPropertyChangedFor(nameof(PortraitScientificFactorialFontSize))]
    [NotifyPropertyChangedFor(nameof(LandscapeKeyNumberFontSize))]
    [NotifyPropertyChangedFor(nameof(LandscapeKeyFunctionFontSize))]
    [NotifyPropertyChangedFor(nameof(LandscapeKeyActionFontSize))]
    [NotifyPropertyChangedFor(nameof(LandscapeKeySmallFunctionFontSize))]
    [NotifyPropertyChangedFor(nameof(LandscapeScientificKeyFontSize))]
    [NotifyPropertyChangedFor(nameof(LandscapeEqualFontSize))]
    private ScaleContext scale = ScaleContext.Identity;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PortraitToolbarFontSize))]
    [NotifyPropertyChangedFor(nameof(PortraitToolbarSetFontSize))]
    [NotifyPropertyChangedFor(nameof(KeyNumberFontSize))]
    [NotifyPropertyChangedFor(nameof(KeyOperatorFontSize))]
    [NotifyPropertyChangedFor(nameof(KeyActionFontSize))]
    [NotifyPropertyChangedFor(nameof(PortraitScientificKeyFontSize))]
    [NotifyPropertyChangedFor(nameof(PortraitScientificFactorialFontSize))]
    private double portraitButtonRowHeight;

    [ObservableProperty]
    private bool isHistoryExpanded;

    [ObservableProperty]
    private string scientificModeText;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AngleModeDisplayText))]
    private string angleModeText;

    [ObservableProperty]
    private bool isError;

    [ObservableProperty]
    private string errorMessageKey = string.Empty;

    [ObservableProperty]
    private int errorPulseTick;

    [ObservableProperty]
    private int resultLandedTick;

    [ObservableProperty]
    private bool isCoachmarkVisible;

    [ObservableProperty]
    private bool isToastVisible;

    [ObservableProperty]
    private string toastMessage = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FilteredHistory))]
    private string historySearchQuery = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSecondModeOff))]
    private bool isSecondMode;

    public bool IsSecondModeOff => !IsSecondMode;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MemoryIndicatorText))]
    private bool hasMemoryRegister;

    public string MemoryIndicatorText => HasMemoryRegister
        ? $"M={FormatMemoryIndicatorValue(calculator.MemoryDisplay)}"
        : string.Empty;

    public string AngleModeDisplayText => Services.AppEdition.IsPro
        ? $"PRO {AngleModeText}"
        : AngleModeText;

    private Action? onCoachmarkDismissed;

    private string FormatMemoryIndicatorValue(string value)
    {
        if (!decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var decimalValue))
        {
            return value;
        }

        var rawValue = decimalValue.ToString("G29", CultureInfo.InvariantCulture);
        var formatted = displayFormatter.FormatForDisplay(rawValue);
        if (formatted.Length <= 12)
        {
            return formatted;
        }

        return NumericFormatter.Format(decimalValue, significantDigits: 7);
    }

    public void ConfigureCoachmark(bool initiallyVisible, Action? onDismissed)
    {
        IsCoachmarkVisible = initiallyVisible;
        onCoachmarkDismissed = onDismissed;
    }

    [RelayCommand]
    private void DismissCoachmark()
    {
        IsCoachmarkVisible = false;
        onCoachmarkDismissed?.Invoke();
    }

    public bool HasMemo => !string.IsNullOrWhiteSpace(CurrentMemo);

    public string ResultAnnouncement =>
        string.IsNullOrWhiteSpace(Expression)
            ? $"결과 {Display}"
            : $"식 {Expression} 결과 {Display}";

    public bool IsPortraitScientificMode => IsScientificMode && !IsLandscape;

    public bool IsPortraitBasicMode => !IsScientificMode && !IsLandscape;

    public bool IsLandscapeScientificMode => IsScientificMode && IsLandscape;

    public bool IsLandscapeBasicMode => !IsScientificMode && IsLandscape;

    public bool IsLargeLandscape => IsLargeScreen && IsLandscape;

    public bool IsLargePortrait => IsLargeScreen && !IsLandscape;

    public double ScaleUniform => Scale.ScaleUniform;

    // Portrait LCD 내부 content는 세로 LCD 높이 비율을 따른다. 폭이 좁은 기기(zfold outer 등)에서
    // ScaleUniform으로 줄이면 결과 폰트/mini history/divider가 좌우 폭 때문에 작고 위로 눌린다.
    // Landscape는 결과 row 높이가 더 빡빡하므로 기존 세로 clipping 안전 스케일을 유지한다.
    public double LcdContentScale => IsLandscape
        ? Math.Min(Scale.ScaleY, Scale.ScaleUniform)
            * (IsTabletLandscapeScale ? S22UltraSizing.TabletLandscapeLcdContentScaleMultiplier : 1.0)
        : Scale.ScaleY;

    // 2026-05-29: Math.Max 제거 — baseline ScaleY 미만(작은 화면)에서 LCD가 화면 비율을 깨고
    // baseline 208dp를 그대로 유지해 lcdHeightRatio가 13~19% 초과로 FAIL 발생 (사용자가 시각으로
    // "lowend LCD가 baseline보다 크다"고 발견한 회귀). 비율 일치 정책 우선.
    public double PortraitDisplayHeight => S22UltraSizing.PortraitDisplayHeightDp * Scale.ScaleY;

    // A gap은 frame inset과 같은 계열이라 scaleUniform으로 맞춘다.
    public double PortraitAGap => S22UltraSizing.PortraitLayoutAGapDp * ScaleUniform;

    public double LandscapeAGap => S22UltraSizing.LandscapeLayoutAGapDp * ScaleUniform;

    // 2026-05-29: baseline representativeRowGapDp = 3.8 측정값에 맞춤 (이전 4.0 고정).
    // 2026-05-31: LCD→첫 버튼 행은 A gap으로 분리했으므로 PortraitGap은 버튼 행 사이 C로만 사용한다.
    public double PortraitGap => S22UltraSizing.PortraitKeypadRowGapDp * Scale.ScaleY;

    public double PortraitToolbarHeight => S22UltraSizing.PortraitToolbarHeightDp * Scale.ScaleY;

    public double PortraitToolbarFontSize => ClampPortraitButtonFont(S22UltraSizing.PortraitToolbarFontSizeDp * Scale.ScaleY);

    public double PortraitToolbarSetFontSize => ClampPortraitButtonFont(S22UltraSizing.PortraitToolbarSetFontSizeDp * Scale.ScaleY);

    public double LandscapeDisplayHeight => S22UltraSizing.LandscapeDisplayHeightDp * Scale.ScaleY;

    public double LandscapeGap => S22UltraSizing.LandscapeGapDp * Scale.ScaleY;

    // KeypadGrid spacing — baseline 비율 유지를 위해 scaleX/scaleY 적용 (2026-05-29 columnGap 26건 FAIL 대응).
    // 2026-06-01: 큰 화면 LargeScreenColumnGapMultiplier(1.14) 제거 — 충실한 비례 스트레치에서 column gap은
    // 큰 화면에서도 순수 ×scaleX여야 columnGapOverKeyWidth 비율이 보존된다(1.14는 큰 화면에서만 gap을 키워 FAIL 유발).
    public double PortraitKeypadColumnGap => S22UltraSizing.PortraitKeypadColumnGapDp
        * Scale.ScaleX
        * (IsLargePortrait ? 0.9 : 1.0);
    public double PortraitKeypadRowGap => S22UltraSizing.PortraitKeypadRowGapDp * Scale.ScaleY;
    public double LandscapeKeypadColumnGap => S22UltraSizing.LandscapeKeypadColumnGapDp * Scale.ScaleX;
    public double LandscapeKeypadRowGap => S22UltraSizing.LandscapeKeypadRowGapDp
        * Scale.ScaleY
        * (IsTabletLandscapeScale ? 1.05 : 1.0);

    private bool IsTabletLandscapeScale => IsLandscape && Scale.ScaleX > 1.5 && Scale.ScaleY > 1.5;

    public double LandscapeToolbarHeight => S22UltraSizing.LandscapeToolbarHeightDp * Scale.ScaleY;

    public double LandscapeToolbarFontSize => S22UltraSizing.LandscapeToolbarFontSizeDp * Scale.ScaleY;

    public double LandscapeTopFunctionFontSize => S22UltraSizing.LandscapeTopFunctionFontSizeDp * Scale.ScaleY;

    public double ScaledDividerThickness => S22UltraSizing.DividerThicknessDp * ScaleUniform;

    public double OuterShellStrokeThickness => S22UltraSizing.OuterShellStrokeThicknessDp * ScaleUniform;

    public double InnerShellStrokeThickness => S22UltraSizing.InnerShellStrokeThicknessDp * ScaleUniform;

    public double DisplayFrameStrokeThickness => S22UltraSizing.DisplayFrameStrokeThicknessDp * ScaleUniform;

    public double DisplayInnerStrokeThickness => S22UltraSizing.DisplayInnerStrokeThicknessDp * ScaleUniform;

    public double KeyBorderWidth => S22UltraSizing.KeyBorderWidthDp * ScaleUniform;

    public double ActiveSecondModeBorderWidth => S22UltraSizing.ActiveSecondModeBorderWidthDp * ScaleUniform;

    public double InactiveSecondModeBorderWidth => S22UltraSizing.InactiveSecondModeBorderWidthDp * ScaleUniform;

    public double OuterShellCornerRadius => S22UltraSizing.OuterShellCornerRadiusDp * ScaleUniform;

    public double InnerShellCornerRadius => S22UltraSizing.InnerShellCornerRadiusDp * ScaleUniform;

    public double DisplayFrameCornerRadius => S22UltraSizing.DisplayFrameCornerRadiusDp * ScaleUniform;

    public double DisplayGlassCornerRadius => S22UltraSizing.DisplayGlassCornerRadiusDp * ScaleUniform;

    public int KeyCornerRadius => Math.Max(1, (int)Math.Round(S22UltraSizing.KeyCornerRadiusDp * ScaleUniform));

    public Point OuterShadowOffset => UseDepthShadows ? new(0, S22UltraSizing.OuterShadowOffsetYDp * ScaleUniform) : Point.Zero;

    public double OuterShadowRadius => UseDepthShadows ? S22UltraSizing.OuterShadowRadiusDp * ScaleUniform : 0;

    public Point DisplayShadowOffset => UseDepthShadows ? new(0, S22UltraSizing.DisplayShadowOffsetYDp * ScaleUniform) : Point.Zero;

    public double DisplayShadowRadius => UseDepthShadows ? S22UltraSizing.DisplayShadowRadiusDp * ScaleUniform : 0;

    public Point KeyShadowOffset => UseDepthShadows ? new(0, S22UltraSizing.KeyShadowOffsetYDp * ScaleUniform) : Point.Zero;

    public double KeyShadowRadius => UseDepthShadows ? S22UltraSizing.KeyShadowRadiusDp * ScaleUniform : 0;

    private static bool UseDepthShadows =>
        !OperatingSystem.IsAndroid() || OperatingSystem.IsAndroidVersionAtLeast(29);

    private double LcdFontScale => IsLandscape
        ? Math.Min(Scale.ScaleY, Scale.ScaleUniform)
            * (IsTabletLandscapeScale ? S22UltraSizing.TabletLandscapeLcdResultFontScaleMultiplier : 1.0)
        : Scale.ScaleY;

    private double LcdStatusScale => IsLandscape
        ? Math.Min(Scale.ScaleY, Scale.ScaleUniform)
            * (IsTabletLandscapeScale ? S22UltraSizing.TabletLandscapeLcdStatusScaleMultiplier : 1.0)
        : Scale.ScaleY;

    public double LcdExpressionFontSize => S22UltraSizing.LcdExpressionFontSizeDp * LcdContentScale;

    public double LcdStatusFontSize => S22UltraSizing.LcdStatusFontSizeDp * LcdStatusScale;

    public double LcdMiniHistoryFontSize => S22UltraSizing.LcdMiniHistoryFontSizeDp * LcdContentScale;

    public double LcdToastFontSize => S22UltraSizing.LcdToastFontSizeDp * LcdContentScale;

    public double LcdGlassVerticalPositionCorrection => GetLcdVerticalPositionCorrection(
        IsLandscape
            ? S22UltraSizing.LandscapeLcdGlassVerticalCorrectionDp
            : S22UltraSizing.PortraitLcdGlassVerticalCorrectionDp);

    public double LcdResultVerticalPositionCorrection => GetLcdVerticalPositionCorrection(
        IsLandscape
            ? S22UltraSizing.LandscapeLcdResultVerticalCorrectionDp
            : S22UltraSizing.PortraitLcdResultVerticalCorrectionDp);

    public bool UsesTabletPortraitResultPositionCorrection => IsTabletPortraitResultCorrectionTarget();

    public double KeyNumberFontSize => ClampPortraitButtonFont(S22UltraSizing.KeyNumberFontSizeDp * Scale.ScaleY);

    public double KeyOperatorFontSize => ClampPortraitButtonFont(S22UltraSizing.KeyOperatorFontSizeDp * Scale.ScaleY);

    public double KeyActionFontSize => ClampPortraitButtonFont(S22UltraSizing.KeyActionFontSizeDp * Scale.ScaleY);

    public double PortraitScientificKeyFontSize => ClampPortraitButtonFont(S22UltraSizing.PortraitScientificKeyFontSizeDp * Scale.ScaleY);

    public double PortraitScientificFactorialFontSize => ClampPortraitButtonFont(S22UltraSizing.PortraitScientificFactorialFontSizeDp * Scale.ScaleY);

    public double LandscapeKeyNumberFontSize => S22UltraSizing.LandscapeKeyNumberFontSizeDp * Scale.ScaleY;

    public double LandscapeKeyFunctionFontSize => S22UltraSizing.LandscapeKeyFunctionFontSizeDp * Scale.ScaleY;

    public double LandscapeKeyActionFontSize => S22UltraSizing.LandscapeKeyActionFontSizeDp * Scale.ScaleY;

    public double LandscapeKeySmallFunctionFontSize => S22UltraSizing.LandscapeKeySmallFunctionFontSizeDp * Scale.ScaleY;

    public double LandscapeScientificKeyFontSize => S22UltraSizing.LandscapeScientificKeyFontSizeDp * Scale.ScaleY;

    public double LandscapeEqualFontSize => S22UltraSizing.LandscapeEqualFontSizeDp * Scale.ScaleY;

    private double GetLcdVerticalPositionCorrection(double coefficient)
    {
        if (IsS22NearScale())
        {
            return 0.0;
        }

        var delta = Scale.ScaleY - 1.0;
        if (Math.Abs(delta) < double.Epsilon)
        {
            return 0.0;
        }

        var direction = delta < 0 ? -1.0 : 1.0;
        return direction * Math.Sqrt(Math.Abs(delta)) * coefficient;
    }

    private bool IsTabletPortraitResultCorrectionTarget()
    {
        if (!IsLargePortrait || IsS22NearScale() || Scale.ScreenWidthDp <= 0)
        {
            return false;
        }

        var aspect = Scale.ScreenHeightDp / Scale.ScreenWidthDp;
        return aspect >= 1.30
            && Scale.ScaleX >= 1.9
            && Scale.ScaleY >= 1.6;
    }

    private bool IsS22NearScale()
        => Math.Abs(Scale.ScaleX - 1.0) <= S22UltraSizing.S22NearScaleToleranceX
           && Math.Abs(Scale.ScaleY - 1.0) <= S22UltraSizing.S22NearScaleToleranceY;

    private double ClampPortraitButtonFont(double fontSize)
    {
        if (PortraitButtonRowHeight <= 0)
        {
            return fontSize;
        }

        return Math.Min(fontSize, PortraitButtonRowHeight * S22UltraSizing.PortraitButtonFontHeightRatio);
    }

    public ObservableCollection<HistoryEntryView> ExpandedHistory { get; } = [];

    public IReadOnlyList<HistoryEntryView> FilteredHistory
    {
        get
        {
            var query = HistorySearchQuery?.Trim();
            if (string.IsNullOrWhiteSpace(query))
            {
                return ExpandedHistory;
            }

            return ExpandedHistory
                .Where(entry =>
                    entry.Expression.Contains(query, StringComparison.OrdinalIgnoreCase)
                    || entry.ResultDisplay.Contains(query, StringComparison.OrdinalIgnoreCase)
                    || (entry.Note?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false))
                .ToList();
        }
    }

    public async Task LoadHistoryAsync()
    {
        var entries = await historyRepository.LoadAsync();
        calculator.LoadHistory(entries);
        RefreshHistory(force: true, updateExpandedHistory: false);
    }

    public void SetIsLandscape(bool value)
    {
        if (IsLandscape == value)
        {
            return;
        }

        IsLandscape = value;
        UpdateDisplay();
    }

    public void SetIsLargeScreen(bool value)
    {
        IsLargeScreen = value;
    }

    public void SetViewportSize(double widthDp, double heightDp)
    {
        ViewportWidth = widthDp;
        ViewportHeight = heightDp;
        var largeScreen = Math.Min(widthDp, heightDp) >= 520;
        var landscape = ShouldUseLandscapeLayout(widthDp, heightDp, largeScreen);
        SetIsLandscape(landscape);
        SetIsLargeScreen(largeScreen);
        // near-square 큰 화면은 width>height라도 portrait 레이아웃이므로, 스케일 baseline도
        // 레이아웃 판정(landscape)을 그대로 따라가야 LCD/키 비례가 portrait 기준으로 계산된다.
        SetScreenSize(widthDp, heightDp, landscape);
    }

    private static bool ShouldUseLandscapeLayout(double widthDp, double heightDp, bool largeScreen)
    {
        if (widthDp <= heightDp)
        {
            return false;
        }

        return !largeScreen || widthDp / heightDp >= 1.1;
    }

    public void SetScreenSize(double widthDp, double heightDp)
        => SetScreenSize(widthDp, heightDp, widthDp > heightDp);

    public void SetScreenSize(double widthDp, double heightDp, bool isLandscape)
    {
        Scale = ScaleContext.FromScreen(widthDp, heightDp, isLandscape);
    }

    partial void OnScaleChanged(ScaleContext value)
    {
        UpdateDisplay();
    }

    [RelayCommand]
    private void PressKey(string key)
    {
        if (key is "=" or "APPLY")
        {
            Apply();
            return;
        }

        if (key is "AC")
        {
            Clear();
            return;
        }

        if (key is "⌫")
        {
            Backspace();
            return;
        }

        if (key is "2nd")
        {
            IsSecondMode = !IsSecondMode;
            return;
        }

        if (key is "MR" or "MS" or "M+" or "M-" or "MC")
        {
            HandleMemoryKey(key);
            return;
        }

        key = ApplySecondMode(key);
        key = ResolveKey(key);
        if (IsExpressionEditing)
        {
            InsertTokenAtCursor(DisplayToken(key));
            AutoExitSecondMode();
            return;
        }

        PrepareExpressionForNextInput(key);

        if (key is "1/x")
        {
            WrapExpressionAsReciprocal();
            calculator.SetExpression(Expression);
            startNewExpressionOnNextInput = false;
            UpdateDisplay();
            AutoExitSecondMode();
            return;
        }

        Expression += DisplayToken(key);
        calculator.SetExpression(Expression);
        startNewExpressionOnNextInput = false;
        UpdateDisplay();
        AutoExitSecondMode();
    }

    private string ApplySecondMode(string key)
    {
        if (!IsSecondMode)
        {
            return key;
        }

        return key switch
        {
            "sin" => "asin",
            "cos" => "acos",
            "tan" => "atan",
            "log" => "10^",
            "ln" => "exp",
            "x²" => "x³",
            _ => key
        };
    }

    private void AutoExitSecondMode()
    {
        if (IsSecondMode)
        {
            IsSecondMode = false;
        }
    }

    private void HandleMemoryKey(string key)
    {
        var isMemoryRecall = key is "MR";
        var historyCount = calculator.History.Count;
        IsExpressionEditing = false;
        ExpressionSelectionLength = 0;
        ExpressionUnfocusRequestTick++;

        if (isMemoryRecall)
        {
            Expression = string.Empty;
        }

        calculator.SetExpression(Expression);
        calculator.Press(key);
        var historyGrew = calculator.History.Count > historyCount;
        Expression = calculator.Expression;
        ExpressionCursorPosition = Expression.Length;
        HasMemoryRegister = calculator.HasMemoryRegister;
        OnPropertyChanged(nameof(MemoryIndicatorText));
        PersistMemoryRegister();
        startNewExpressionOnNextInput = false;
        if (historyGrew)
        {
            SaveHistory();
            RefreshHistory(force: true);
        }

        UpdateDisplay();
        startNewExpressionOnNextInput = true;
    }

    private void PersistMemoryRegister()
    {
        if (memoryRegisterStore is null)
        {
            return;
        }

        if (calculator.HasMemoryRegister)
        {
            memoryRegisterStore.Save(calculator.MemoryDisplay);
        }
        else
        {
            memoryRegisterStore.Clear();
        }
    }

    [RelayCommand]
    private void Apply()
    {
        IsExpressionEditing = false;
        ExpressionSelectionLength = 0;
        calculator.SetExpression(Expression);
        calculator.SetNextHistoryNote(CurrentMemo);
        var historyCount = calculator.History.Count;
        calculator.Press("APPLY");
        var historyGrew = calculator.History.Count > historyCount;
        if (historyGrew)
        {
            CurrentMemo = string.Empty;
        }

        Expression = calculator.Expression;
        ExpressionCursorPosition = Expression.Length;
        startNewExpressionOnNextInput = true;
        ExpressionUnfocusRequestTick++;
        SaveHistory();
        RefreshHistory(force: true);
        UpdateDisplay();
        if (historyGrew && !IsError)
        {
            ResultLandedTick++;
        }
    }

    [RelayCommand]
    private void Clear()
    {
        IsExpressionEditing = false;
        ExpressionCursorPosition = 0;
        ExpressionSelectionLength = 0;
        startNewExpressionOnNextInput = false;
        CurrentMemo = string.Empty;
        calculator.Press("AC");
        Expression = calculator.Expression;
        UpdateDisplay();
    }

    [RelayCommand]
    private async Task PasteExpressionAsync()
    {
        var clipboardService = Clipboard;
        if (clipboardService is null)
        {
            return;
        }

        var text = await clipboardService.GetTextAsync();
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        var sanitized = SanitizeForExpression(text);
        if (string.IsNullOrEmpty(sanitized))
        {
            return;
        }

        if (IsExpressionEditing)
        {
            InsertTokenAtCursor(sanitized);
        }
        else
        {
            PrepareExpressionForNextInput("0");
            Expression += sanitized;
            calculator.SetExpression(Expression);
            ExpressionCursorPosition = Expression.Length;
            startNewExpressionOnNextInput = false;
            UpdateDisplay();
        }

        await ShowToastAsync(localize("Toast_Pasted"));
    }

    private static string SanitizeForExpression(string raw)
    {
        var builder = new System.Text.StringBuilder(raw.Length);
        foreach (var ch in raw)
        {
            if (char.IsDigit(ch) || ch is '+' or '-' or '*' or '/' or '×' or '÷' or '−' or '.' or '(' or ')' or 'e' or 'π' or '^' or '%' or ' ')
            {
                builder.Append(ch);
            }
        }

        return builder.ToString();
    }

    [RelayCommand]
    private void Backspace()
    {
        if (IsExpressionEditing)
        {
            BackspaceAtCursor();
            return;
        }

        startNewExpressionOnNextInput = false;
        if (Expression.Length > 0)
        {
            Expression = Expression[..^1];
        }

        calculator.SetExpression(Expression);
        UpdateDisplay();
    }

    public void BeginExpressionEditing()
    {
        IsExpressionEditing = true;
        startNewExpressionOnNextInput = false;
        ExpressionCursorPosition = Math.Clamp(ExpressionCursorPosition, 0, Expression.Length);
        ExpressionSelectionLength = Math.Clamp(ExpressionSelectionLength, 0, Expression.Length - ExpressionCursorPosition);
    }

    public void EndExpressionEditing()
    {
        IsExpressionEditing = false;
        ExpressionSelectionLength = 0;
    }

    [RelayCommand]
    private void ToggleScientific()
    {
        IsScientificMode = !IsScientificMode;
        ScientificModeText = IsScientificMode ? "SCI+" : "SCI";
    }

    [RelayCommand]
    private void ToggleAngle()
    {
        calculator.ToggleAngleMode();
        AngleMode = calculator.AngleMode;
        AngleModeText = AngleMode switch
        {
            AngleMode.Degrees => "DEG",
            AngleMode.Radians => "RAD",
            _ => "GRA"
        };
        UpdateDisplay();
    }

    [RelayCommand]
    private Task OpenSettings()
    {
        return navigationService.GoToAsync("settings");
    }

    [RelayCommand]
    private async Task OpenTools()
    {
        var selectedKey = await Dialogs.PickToolAsync();
        switch (selectedKey)
        {
            case "Tools_UnitConverter":
                await navigationService.GoToAsync("units");
                break;
            case "Settings_Currency":
                await navigationService.GoToAsync("currency");
                break;
            case "Tools_Statistics":
                await navigationService.GoToAsync("statistics");
                break;
            case "Tools_Graph":
                await navigationService.GoToAsync("graph");
                break;
            case "Settings_Programmer":
                await navigationService.GoToAsync("programmer");
                break;
        }
    }

    [RelayCommand]
    private async Task CopyResult()
    {
        var clipboardService = Clipboard;
        if (clipboardService is null || IsError || string.IsNullOrEmpty(Display))
        {
            return;
        }

        await clipboardService.SetTextAsync(Display);
        await ShowToastAsync(localize("Toast_Copied"));
    }

    private async Task ShowToastAsync(string message)
    {
        ToastMessage = message;
        IsToastVisible = true;
        var token = ++toastDismissToken;
        await Task.Delay(1500);
        if (token == toastDismissToken)
        {
            IsToastVisible = false;
        }
    }

    [RelayCommand]
    private void OpenHistory()
    {
        IsHistoryExpanded = true;
        RefreshHistory(force: true, updateExpandedHistory: true);
    }

    [RelayCommand]
    private void CloseHistory()
    {
        IsHistoryExpanded = false;
    }

    public bool TryHandleBackNavigation()
    {
        if (!IsHistoryExpanded)
        {
            return false;
        }

        IsHistoryExpanded = false;
        return true;
    }

    [RelayCommand]
    private async Task EditMemo()
    {
        if (startNewExpressionOnNextInput)
        {
            var latestCalculation = calculator.History.FirstOrDefault(static entry => entry.Kind == StandardHistoryEntryKind.Calculation);
            if (latestCalculation is not null)
            {
                var historyNote = await Dialogs.EditHistoryNoteAsync(latestCalculation);
                if (historyNote is null)
                {
                    return;
                }

                calculator.UpdateHistoryNote(latestCalculation, historyNote);
                CurrentMemo = string.Empty;
                SaveHistory();
                RefreshHistory(force: true);
                return;
            }
        }

        var prompt = string.IsNullOrWhiteSpace(Expression) ? "Current calculation" : Expression;
        var note = await Dialogs.EditCurrentMemoAsync(prompt, CurrentMemo);
        if (note is null)
        {
            return;
        }

        CurrentMemo = note.Trim();
    }

    [RelayCommand]
    private void UseHistoryEntry(StandardHistoryEntry? entry)
    {
        if (entry is null)
        {
            return;
        }

        calculator.UseHistoryResult(entry);
        Expression = calculator.Expression;
        startNewExpressionOnNextInput = false;
        IsHistoryExpanded = false;
        UpdateDisplay();
    }

    [RelayCommand]
    private void DeleteHistoryEntry(StandardHistoryEntry? entry)
    {
        if (entry is null || !calculator.DeleteHistoryEntry(entry))
        {
            return;
        }

        SaveHistory();
        RefreshHistory(force: true);
    }

    [RelayCommand]
    private async Task EditHistoryNote(StandardHistoryEntry? entry)
    {
        if (entry is null)
        {
            return;
        }

        var note = await Dialogs.EditHistoryNoteAsync(entry);
        if (note is null)
        {
            return;
        }

        calculator.UpdateHistoryNote(entry, note);
        SaveHistory();
        RefreshHistory(force: true);
    }

    [RelayCommand]
    private async Task ExportHistoryCsvAsync()
    {
        var exportService = HistoryExportService;
        if (exportService is null || calculator.History.Count == 0)
        {
            return;
        }

        var path = await exportService.ExportCsvAsync(calculator.History);
        var share = ShareService;
        if (share is not null)
        {
            await share.ShareFileAsync(path, localize("History_ExportCsv"));
        }
    }

    [RelayCommand]
    private async Task ClearHistory()
    {
        if (calculator.History.Count == 0)
        {
            return;
        }

        if (!await Dialogs.ConfirmClearHistoryAsync())
        {
            return;
        }

        calculator.ClearHistory();
        await historyRepository.ClearAsync();
        RefreshHistory(force: true);
    }

    private string ResolveKey(string key)
    {
        return key is "()"
            ? SmartParenthesisPolicy.GetNextToken(GetExpressionBeforeCursor())
            : key;
    }

    private string GetExpressionBeforeCursor()
    {
        if (!IsExpressionEditing)
        {
            return Expression;
        }

        var cursor = Math.Clamp(ExpressionCursorPosition, 0, Expression.Length);
        return Expression[..cursor];
    }

    private void InsertTokenAtCursor(string token)
    {
        var cursor = Math.Clamp(ExpressionCursorPosition, 0, Expression.Length);
        var selectionLength = Math.Clamp(ExpressionSelectionLength, 0, Expression.Length - cursor);
        Expression = string.Concat(
            Expression.AsSpan(0, cursor),
            token,
            Expression.AsSpan(cursor + selectionLength));
        ExpressionCursorPosition = cursor + token.Length;
        ExpressionSelectionLength = 0;
        startNewExpressionOnNextInput = false;
        calculator.SetExpression(Expression);
        UpdateDisplay();
    }

    private void BackspaceAtCursor()
    {
        var cursor = Math.Clamp(ExpressionCursorPosition, 0, Expression.Length);
        var selectionLength = Math.Clamp(ExpressionSelectionLength, 0, Expression.Length - cursor);
        if (selectionLength > 0)
        {
            Expression = string.Concat(
                Expression.AsSpan(0, cursor),
                Expression.AsSpan(cursor + selectionLength));
            ExpressionCursorPosition = cursor;
        }
        else if (cursor > 0)
        {
            Expression = string.Concat(
                Expression.AsSpan(0, cursor - 1),
                Expression.AsSpan(cursor));
            ExpressionCursorPosition = cursor - 1;
        }

        ExpressionSelectionLength = 0;
        startNewExpressionOnNextInput = false;
        calculator.SetExpression(Expression);
        UpdateDisplay();
    }

    private void PrepareExpressionForNextInput(string key)
    {
        if (!startNewExpressionOnNextInput)
        {
            return;
        }

        if (ResultLockedInputPolicy.ShouldContinueFromResult(key) && calculator.Display != "Error")
        {
            Expression = calculator.Display;
            calculator.SetExpression(Expression);
            return;
        }

        CurrentMemo = string.Empty;
        calculator.Press("AC");
        Expression = calculator.Expression;
        if (key is ".")
        {
            Expression = "0";
            calculator.SetExpression(Expression);
        }
    }

    private void WrapExpressionAsReciprocal()
    {
        var source = string.IsNullOrWhiteSpace(Expression)
            ? calculator.Display == "Error" ? "0" : calculator.Display
            : Expression;
        Expression = $"1/({source})";
    }

    private void UpdateDisplay()
    {
        var rawText = GetDisplayText();
        var wasError = IsError;
        if (calculator.Display == "Error")
        {
            ErrorMessageKey = calculator.LastError switch
            {
                CalculatorErrorKind.DivideByZero => "Errors_DivideByZero",
                CalculatorErrorKind.Overflow => "Errors_Overflow",
                CalculatorErrorKind.DomainError => "Errors_DomainError",
                _ => "Errors_Generic"
            };
            Display = localize(ErrorMessageKey);
            IsError = true;
            if (!wasError)
            {
                ErrorPulseTick++;
            }
        }
        else
        {
            Display = rawText;
            IsError = false;
            ErrorMessageKey = string.Empty;
        }
        DisplayFontSize = displayFormatter.GetResultFontSize(Display, IsLandscape) * LcdFontScale;
        RefreshHistory();
    }

    private string GetDisplayText()
    {
        if (!startNewExpressionOnNextInput && !string.IsNullOrWhiteSpace(Expression))
        {
            if (IsNumericLiteral(Expression))
            {
                lastValidDisplayText = displayFormatter.FormatForDisplay(Expression, IsLandscape);
                return lastValidDisplayText;
            }

            if (calculator.TryPreviewExpression(Expression, out var preview))
            {
                lastValidDisplayText = displayFormatter.FormatForDisplay(preview, IsLandscape);
                return lastValidDisplayText;
            }

            return lastValidDisplayText;
        }

        lastValidDisplayText = displayFormatter.FormatForDisplay(calculator.Display, IsLandscape);
        return lastValidDisplayText;
    }

    private static bool IsNumericLiteral(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var text = value.Trim();
        if (text[0] is '+' or '-' or '−')
        {
            text = text[1..];
        }

        var hasDigit = false;
        var hasDecimalPoint = false;
        foreach (var character in text)
        {
            if (char.IsDigit(character))
            {
                hasDigit = true;
                continue;
            }

            if (character == '.' && !hasDecimalPoint)
            {
                hasDecimalPoint = true;
                continue;
            }

            return false;
        }

        return hasDigit;
    }

    private void RefreshHistory(bool force = false, bool updateExpandedHistory = true)
    {
        var now = DateTimeOffset.UtcNow;
        if (!force && now - lastHistoryRefresh < HistoryRefreshInterval)
        {
            return;
        }

        lastHistoryRefresh = now;
        var history = calculator.History.ToList();
        var preview = string.Join(
            Environment.NewLine,
            HistoryPreviewFormatter.BuildMiniPreview(
                history.Select(entry => entry with { Result = displayFormatter.FormatForDisplay(entry.Result, IsLandscape) }),
                MiniHistoryLineLimit,
                MiniHistoryCharactersPerLine));
        if (string.IsNullOrWhiteSpace(preview) && string.IsNullOrWhiteSpace(Expression))
        {
            preview = $"{localize("Empty_MainHint1")}{Environment.NewLine}{localize("Empty_MainHint2")}";
        }
        MiniHistoryPreview = preview;

        if (updateExpandedHistory)
        {
            ExpandedHistory.Clear();
            foreach (var entry in history)
            {
                ExpandedHistory.Add(new HistoryEntryView(entry, displayFormatter.FormatForDisplay(entry.Result, IsLandscape)));
            }
        }
    }

    private void SaveHistory()
    {
        _ = historyRepository.SaveAsync(calculator.History);
    }

    private static string DisplayToken(string key)
    {
        return key switch
        {
            "√" => "√(",
            "sin" => "sin(",
            "cos" => "cos(",
            "tan" => "tan(",
            "asin" => "asin(",
            "acos" => "acos(",
            "atan" => "atan(",
            "sinh" => "sinh(",
            "cosh" => "cosh(",
            "tanh" => "tanh(",
            "log" => "log(",
            "ln" => "ln(",
            "exp" => "exp(",
            "10^" => "10^(",
            "x²" => "^2",
            "x³" => "^3",
            _ => key
        };
    }
}

public sealed record HistoryEntryView(StandardHistoryEntry Entry, string ResultDisplay)
{
    public string CreatedAtDisplay => Entry.CreatedAtDisplay;

    public string Expression => Entry.Expression;

    public string Note => Entry.Note;

    public bool HasNote => Entry.HasNote;
}

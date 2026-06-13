using Microsoft.Extensions.Logging;
using ScientificCalculator.Mobile.Services;
using ScientificCalculator.Mobile.ViewModels;
#if ANDROID
using Microsoft.Maui.Handlers;
#endif

namespace ScientificCalculator.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        StartupTrace.Mark("CreateMauiApp:start");
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                fonts.AddFont("DSEG7Classic-Bold.ttf", "Dseg7ClassicBold");
            });

#if RETROSCICALC_SENTRY
        var sentryDsn = Environment.GetEnvironmentVariable("RETROSCICALC_SENTRY_DSN");
        if (!string.IsNullOrWhiteSpace(sentryDsn))
        {
            builder.UseSentry(options =>
            {
                options.Dsn = sentryDsn;
                options.TracesSampleRate = 0.1;
                options.SendDefaultPii = false;
                options.IncludeTitleInBreadcrumbs = true;
#if DEBUG
                options.Debug = true;
#endif
            });
        }
#endif

#if ANDROID
        EntryHandler.Mapper.AppendToMapping("CalculatorExpressionInput", (handler, view) =>
        {
            if (view.AutomationId == "ExpressionEntry")
            {
                handler.PlatformView.ShowSoftInputOnFocus = false;
                handler.PlatformView.Background = null;
                handler.PlatformView.SetBackgroundColor(Android.Graphics.Color.Transparent);
                handler.PlatformView.SetPadding(0, 0, 0, 0);
                handler.PlatformView.SetIncludeFontPadding(false);
                handler.PlatformView.Gravity = Android.Views.GravityFlags.CenterVertical | Android.Views.GravityFlags.Start;
            }
        });

        // LCD 결과 라벨(DSEG7Classic)에는 콤마 글리프가 없어, 천 단위 콤마가 들어가면 시스템 폰트로
        // 폴백된다. Android 기본 fallbackLineSpacing이 줄 높이를 폴백 폰트 메트릭까지 팽창시키면
        // 결과 숫자 baseline이 아래로 끌려 내려가고(꺼짐), 짧은 가로 결과 행에서는 하단이 잘린다.
        // 줄 메트릭을 주 폰트(DSEG)에 고정해 콤마 유무와 무관하게 숫자 세로 위치를 안정시킨다.
        LabelHandler.Mapper.AppendToMapping("LcdResultLineMetrics", (handler, view) =>
        {
            if (view.AutomationId == "Lcd_Result")
            {
                handler.PlatformView.SetIncludeFontPadding(false);
                if (OperatingSystem.IsAndroidVersionAtLeast(28))
                {
                    handler.PlatformView.FallbackLineSpacing = false;
                }
            }
        });

        // 실패 실험 기록(2026-06-12, 재시도 금지 #3): xperia/flagship 가로의 베이스라인 아래 절단을
        // LastBaselineToBottomHeight로 막으려 했으나, 이 API는 내부적으로 TextView bottom padding을
        // 설정할 뿐이라 직후 code-behind ApplyLcdResultPadding의 Padding 적용에 덮여 무효였다
        // (S22/xperia/flagship 캡처 모두 변화 0). 베이스라인 아래 절단은 패딩 계열 레버로는 못 막는다.

        // 근본 원인 기록(2026-06-12): 원본 DSEG7Classic은 hhea/typo/win descent=0을 선언해 라인박스가
        // 베이스라인에서 끝났고, 콤마(폰트에 글리프 없음 → 시스템 폴백)의 꼬리와 숫자 하단 AA는 전부
        // 베이스라인 아래라 일부 AVD 렌더 경로(xperia/flagship 가로)에서 플랫 컷됐다(콤마가 점으로 보임).
        // 해결: 폰트 자체에 descent 0.24em 패치(SegClassic RSC로 개명, OFL RFN 준수) — 패딩/높이/번역
        // 어떤 앱 코드 조합으로도 "레이아웃에 없는 공간"은 만들 수 없으므로 폰트 패치가 유일한 근본 수정이다.
#endif

#if DEBUG
        builder.Logging.AddDebug();
#endif

        // First-screen critical services: eager Singleton (used by MainPage on cold launch)
        builder.Services.AddSingleton<ILocalizationService, LocalizationService>();
        builder.Services.AddSingleton<IThemeService, ThemeService>();
        builder.Services.AddSingleton<INavigationService, PageNavigationService>();
        builder.Services.AddSingleton<IDialogService, DialogService>();
        builder.Services.AddSingleton<IDisplayFormatter, DisplayFormatter>();
        builder.Services.AddSingleton<ICalculatorEngineFactory, CalculatorEngineFactory>();
        builder.Services.AddSingleton<IResponsiveLayoutService, ResponsiveLayoutService>();
        builder.Services.AddSingleton<IHapticService, HapticService>();
        builder.Services.AddSingleton<IHistoryRepository, JsonHistoryRepository>();
        builder.Services.AddSingleton<IMemoryRegisterStore, MemoryRegisterStore>();
        builder.Services.AddSingleton<ICrashLogService, CrashLogService>();

        // Secondary services: keep Singleton but lifecycle remains lazy via .NET DI
        // (instances created on first GetService call, not at app boot)
        builder.Services.AddSingleton<SoundSettings>();
        builder.Services.AddSingleton<ISoundSettings>(services => services.GetRequiredService<SoundSettings>());
        builder.Services.AddSingleton<ISoundService>(services => services.GetRequiredService<SoundSettings>());
        builder.Services.AddSingleton<IMotionSettings, MotionSettings>();
        builder.Services.AddSingleton<IClipboardService, ClipboardService>();
        builder.Services.AddSingleton<IShareService, ShareService>();

        // Tool-page-only services: switch to Transient so they are not held in memory after
        // a tool page closes, and the cold-launch path never touches them.
        builder.Services.AddTransient<IHistoryExportService, HistoryExportService>();
        builder.Services.AddTransient<IUnitConversionStore, UnitConversionStore>();
        builder.Services.AddTransient<IProgrammerConversionStore, ProgrammerConversionStore>();
        builder.Services.AddSingleton<ICurrencyConversionStore, CurrencyConversionStore>();
        builder.Services.AddSingleton(_ => new HttpClient());
        builder.Services.AddSingleton<ICurrencyRateService, FrankfurterCurrencyRateService>();
        builder.Services.AddTransient<IGraphExportService, GraphExportService>();
        builder.Services.AddTransient<IMainPageDialogs, MainPageDialogs>();
        builder.Services.AddTransient<MainViewModel>(services =>
        {
            var localization = services.GetRequiredService<ILocalizationService>();
            return new MainViewModel(
                services.GetRequiredService<ICalculatorEngineFactory>(),
                services.GetRequiredService<IHistoryRepository>(),
                services.GetRequiredService<IDisplayFormatter>(),
                services.GetRequiredService<INavigationService>(),
                () => services.GetRequiredService<IMainPageDialogs>(),
                key => localization[key],
                () => services.GetRequiredService<IClipboardService>(),
                () => services.GetRequiredService<IHistoryExportService>(),
                () => services.GetRequiredService<IShareService>(),
                services.GetRequiredService<IMemoryRegisterStore>());
        });
        builder.Services.AddSingleton<IHapticSettings, HapticSettingsAdapter>();
        builder.Services.AddSingleton<ISettingsDialog, SettingsDialog>();
        builder.Services.AddSingleton<IExternalLauncher, ExternalLauncher>();
        builder.Services.AddSingleton<IAppInfoService, AppInfoService>();
        builder.Services.AddTransient<SettingsViewModel>(services =>
        {
            var localization = services.GetRequiredService<ILocalizationService>();
            return new SettingsViewModel(
                services.GetRequiredService<IThemeService>(),
                services.GetRequiredService<IHapticSettings>(),
                services.GetRequiredService<ISoundSettings>(),
                services.GetRequiredService<INavigationService>(),
                services.GetRequiredService<ISettingsDialog>(),
                services.GetRequiredService<IExternalLauncher>(),
                services.GetRequiredService<IAppInfoService>(),
                key => localization[key],
                services.GetRequiredService<IMotionSettings>());
        });
        builder.Services.AddTransient<UnitConverterViewModel>(services =>
        {
            var localization = services.GetRequiredService<ILocalizationService>();
            return new UnitConverterViewModel(
                services.GetRequiredService<IUnitConversionStore>(),
                key => localization[key]);
        });
        builder.Services.AddTransient<CurrencyConverterViewModel>(services =>
        {
            var localization = services.GetRequiredService<ILocalizationService>();
            return new CurrencyConverterViewModel(
                services.GetRequiredService<ICurrencyRateService>(),
                services.GetRequiredService<ICurrencyConversionStore>(),
                key => localization[key]);
        });
        builder.Services.AddTransient<StatisticsViewModel>(services =>
        {
            var localization = services.GetRequiredService<ILocalizationService>();
            return new StatisticsViewModel(key => localization[key], services.GetRequiredService<IClipboardService>());
        });
        builder.Services.AddTransient<ProgrammerViewModel>(services =>
        {
            var localization = services.GetRequiredService<ILocalizationService>();
            return new ProgrammerViewModel(
                services.GetRequiredService<IProgrammerConversionStore>(),
                key => localization[key]);
        });
        builder.Services.AddTransient<GraphViewModel>(services =>
        {
            var localization = services.GetRequiredService<ILocalizationService>();
            return new GraphViewModel(
                new Calculator.Core.GraphSeriesGenerator(),
                services.GetRequiredService<IGraphExportService>(),
                key => localization[key],
                services.GetRequiredService<IThemeService>(),
                LookupResourceColor);
        });

        StartupTrace.Mark("CreateMauiApp:before-build");
        var app = builder.Build();
        StartupTrace.Mark("CreateMauiApp:built");
        return app;
    }

    private static Color? LookupResourceColor(string key)
    {
        if (Application.Current?.Resources is { } resources
            && resources.TryGetValue(key, out var value)
            && value is Color color)
        {
            return color;
        }

        return null;
    }
}

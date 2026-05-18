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
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseSentry(options =>
            {
                // DSN must be configured before public release. Placeholder keeps
                // the SDK in self-disabled mode (no events sent) until set.
                options.Dsn = Environment.GetEnvironmentVariable("RETROSCICALC_SENTRY_DSN") ?? string.Empty;
                options.TracesSampleRate = 0.1;
                options.SendDefaultPii = false;
                options.IncludeTitleInBreadcrumbs = true;
#if DEBUG
                options.Debug = true;
#endif
            })
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                fonts.AddFont("DSEG7Classic-Bold.ttf", "Dseg7ClassicBold");
            });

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
#endif

#if DEBUG
        builder.Logging.AddDebug();
#endif

        // First-screen critical services: eager Singleton (used by MainPage on cold launch)
        builder.Services.AddSingleton<ILocalizationService, LocalizationService>();
        builder.Services.AddSingleton<IThemeService, ThemeService>();
        builder.Services.AddSingleton<INavigationService, ShellNavigationService>();
        builder.Services.AddSingleton<IDialogService, DialogService>();
        builder.Services.AddSingleton<IDisplayFormatter, DisplayFormatter>();
        builder.Services.AddSingleton<ICalculatorEngineFactory, CalculatorEngineFactory>();
        builder.Services.AddSingleton<IResponsiveLayoutService, ResponsiveLayoutService>();
        builder.Services.AddSingleton<IHapticService, HapticService>();
        builder.Services.AddSingleton<IHistoryRepository, JsonHistoryRepository>();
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
                services.GetRequiredService<IMainPageDialogs>(),
                key => localization[key],
                services.GetRequiredService<IClipboardService>(),
                services.GetRequiredService<IHistoryExportService>(),
                services.GetRequiredService<IShareService>());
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

        return builder.Build();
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

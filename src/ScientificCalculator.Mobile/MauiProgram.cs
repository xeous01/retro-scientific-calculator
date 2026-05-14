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
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

#if ANDROID
        EntryHandler.Mapper.AppendToMapping("CalculatorExpressionInput", (handler, view) =>
        {
            if (view.AutomationId == "ExpressionEntry")
            {
                handler.PlatformView.ShowSoftInputOnFocus = false;
            }
        });
#endif

#if DEBUG
        builder.Logging.AddDebug();
#endif

        builder.Services.AddSingleton<IThemeService, ThemeService>();
        builder.Services.AddSingleton<ILocalizationService, LocalizationService>();
        builder.Services.AddSingleton<INavigationService, ShellNavigationService>();
        builder.Services.AddSingleton<IDialogService, DialogService>();
        builder.Services.AddSingleton<IHistoryRepository, JsonHistoryRepository>();
        builder.Services.AddSingleton<IDisplayFormatter, DisplayFormatter>();
        builder.Services.AddSingleton<IResponsiveLayoutService, ResponsiveLayoutService>();
        builder.Services.AddSingleton<ICalculatorEngineFactory, CalculatorEngineFactory>();
        builder.Services.AddSingleton<IHapticService, HapticService>();
        builder.Services.AddSingleton<IHistoryExportService, HistoryExportService>();
        builder.Services.AddTransient<IMainPageDialogs, MainPageDialogs>();
        builder.Services.AddTransient<MainViewModel>();

        return builder.Build();
    }
}

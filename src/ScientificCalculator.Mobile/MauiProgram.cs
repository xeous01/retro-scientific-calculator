using Microsoft.Extensions.Logging;
using ScientificCalculator.Mobile.Services;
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

        return builder.Build();
    }
}

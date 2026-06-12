using Android.Graphics.Drawables;
using Android.Views;
using Microsoft.Maui.Platform;

namespace ScientificCalculator.Mobile.Services;

#pragma warning disable CA1416, CA1422
public sealed partial class ThemeService
{
    // Layout QA mode: keep system/cutout areas black so screen bounds and unused space
    // remain obvious while tuning phone sizes. Set false before release to restore
    // theme-matched system bars. (release: false — system bars follow the theme)
    private static readonly bool UseBlackSystemBackgroundForLayoutQa = false;

    static partial void ApplyPlatformSystemBars(CalculatorTheme theme)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            var activity = Platform.CurrentActivity;
            var window = activity?.Window;
            if (window is null)
            {
                return;
            }

            var background = ResolveSystemBarColor(theme);
            var androidColor = background.ToPlatform();
            var useDarkIcons = IsLightColor(background);

            window.SetBackgroundDrawable(new ColorDrawable(androidColor));
            window.DecorView.SetBackgroundColor(androidColor);

            // Deprecated on API 35+, but MAUI opts this app out of edge-to-edge
            // enforcement, so the calls still take effect there (verified on the
            // API 36 S22 AVD: colors.xml colorPrimaryDark painted the status bar
            // until overridden here). When edge-to-edge applies they become no-ops
            // and the window background above provides the color instead.
            window.SetStatusBarColor(androidColor);
            window.SetNavigationBarColor(androidColor);

            if (OperatingSystem.IsAndroidVersionAtLeast(29))
            {
                window.StatusBarContrastEnforced = false;
                window.NavigationBarContrastEnforced = false;
            }

            ApplySystemBarIconContrast(window, useDarkIcons);
        });
    }

    private static Microsoft.Maui.Graphics.Color ResolveSystemBarColor(CalculatorTheme theme)
    {
        if (UseBlackSystemBackgroundForLayoutQa)
        {
            return Microsoft.Maui.Graphics.Colors.Black;
        }

        if (Application.Current?.Resources.TryGetValue("PageBackground", out var value) == true
            && value is Microsoft.Maui.Graphics.Color color)
        {
            return color;
        }

        // Fallbacks mirror each theme's PageBackground in Resources/Themes/*.xaml.
        return theme switch
        {
            CalculatorTheme.PureDark => Microsoft.Maui.Graphics.Color.FromArgb("#20241F"),
            CalculatorTheme.SolarLight => Microsoft.Maui.Graphics.Color.FromArgb("#EFEBDD"),
            CalculatorTheme.Sepia => Microsoft.Maui.Graphics.Color.FromArgb("#DED1B8"),
            CalculatorTheme.BrushedAluminum => Microsoft.Maui.Graphics.Color.FromArgb("#CDD2CE"),
            CalculatorTheme.EngineerWorkstation => Microsoft.Maui.Graphics.Color.FromArgb("#090A0C"),
            _ => Microsoft.Maui.Graphics.Color.FromArgb("#D9D7BF")
        };
    }

    private static bool IsLightColor(Microsoft.Maui.Graphics.Color color)
    {
        var luminance = (0.299 * color.Red) + (0.587 * color.Green) + (0.114 * color.Blue);
        return luminance > 0.55;
    }

    private static void ApplySystemBarIconContrast(Android.Views.Window window, bool useDarkIcons)
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(30))
        {
            var appearance = useDarkIcons
                ? WindowInsetsControllerAppearance.LightStatusBars | WindowInsetsControllerAppearance.LightNavigationBars
                : WindowInsetsControllerAppearance.None;
            const WindowInsetsControllerAppearance mask =
                WindowInsetsControllerAppearance.LightStatusBars | WindowInsetsControllerAppearance.LightNavigationBars;

            window.InsetsController?.SetSystemBarsAppearance((int)appearance, (int)mask);
            return;
        }

        if (OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            window.DecorView.SystemUiFlags = useDarkIcons
                ? SystemUiFlags.LightStatusBar | SystemUiFlags.LightNavigationBar
                : 0;
            return;
        }

        if (OperatingSystem.IsAndroidVersionAtLeast(23))
        {
            window.DecorView.SystemUiFlags = useDarkIcons
                ? SystemUiFlags.LightStatusBar
                : 0;
        }
    }
}
#pragma warning restore CA1416, CA1422

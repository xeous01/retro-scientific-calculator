using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using System.Globalization;

namespace ScientificCalculator.Mobile;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
#if DEBUG
        var forceCrashLog = Intent?.GetBooleanExtra("forceCrashLog", false) == true;
#endif
        base.OnCreate(savedInstanceState);
#if DEBUG
        if (forceCrashLog)
        {
            throw new InvalidOperationException("Intentional crash log verification.");
        }
#endif

        ApplyAndroidCulture();

        if (!OperatingSystem.IsAndroidVersionAtLeast(35))
        {
            Window?.SetStatusBarColor(Android.Graphics.Color.ParseColor("#D9D7BF"));
            Window?.SetNavigationBarColor(Android.Graphics.Color.Black);
        }

        if (OperatingSystem.IsAndroidVersionAtLeast(23) && !OperatingSystem.IsAndroidVersionAtLeast(30))
        {
            Window!.DecorView.SystemUiFlags = SystemUiFlags.LightStatusBar;
        }
    }

    private void ApplyAndroidCulture()
    {
        var languageTag = GetApplicationLanguageTag() ?? GetConfigurationLanguageTag();
        if (string.IsNullOrWhiteSpace(languageTag))
        {
            return;
        }

        try
        {
            var culture = CultureInfo.GetCultureInfo(languageTag.Replace("_", "-", StringComparison.Ordinal));
            CultureInfo.DefaultThreadCurrentCulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;
            Thread.CurrentThread.CurrentCulture = culture;
            Thread.CurrentThread.CurrentUICulture = culture;
        }
        catch (CultureNotFoundException)
        {
            // Fall back to the runtime culture when Android reports an unsupported locale tag.
        }
    }

    private string? GetApplicationLanguageTag()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(33))
        {
            return null;
        }

        var localeManager = GetSystemService(global::Android.Content.Context.LocaleService) as LocaleManager;
        var locales = localeManager?.ApplicationLocales;
        return locales is not null && locales.Size() > 0
            ? locales.Get(0)?.ToLanguageTag()
            : null;
    }

    private string? GetConfigurationLanguageTag()
    {
        var configuration = Resources?.Configuration;
        return OperatingSystem.IsAndroidVersionAtLeast(24)
            ? configuration?.Locales.Get(0)?.ToLanguageTag()
            : configuration?.Locale?.ToLanguageTag();
    }
}

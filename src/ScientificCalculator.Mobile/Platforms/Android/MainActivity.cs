using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using Android.Widget;
using System.Globalization;
using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        Services.StartupTrace.Mark("MainActivity:OnCreate:start");
#if DEBUG
        var forceCrashLog = Intent?.GetBooleanExtra("forceCrashLog", false) == true;
#endif
        base.OnCreate(savedInstanceState);
        Services.StartupTrace.Mark("MainActivity:OnCreate:base-done");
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
        Services.StartupTrace.Mark("MainActivity:OnCreate:end");
    }

    public override bool DispatchKeyEvent(KeyEvent? e)
    {
        if (e is null || e.Action != KeyEventActions.Down)
        {
            return base.DispatchKeyEvent(e);
        }

        if (CurrentFocus is EditText)
        {
            return base.DispatchKeyEvent(e);
        }

        var token = MapKeyToToken(e);
        if (token is null)
        {
            return base.DispatchKeyEvent(e);
        }

        var viewModel = FindCurrentMainViewModel();
        if (viewModel is null || viewModel.PressKeyCommand is null)
        {
            return base.DispatchKeyEvent(e);
        }

        if (viewModel.PressKeyCommand.CanExecute(token))
        {
            viewModel.PressKeyCommand.Execute(token);
            return true;
        }

        return base.DispatchKeyEvent(e);
    }

    private static MainViewModel? FindCurrentMainViewModel()
    {
        var current = Microsoft.Maui.Controls.Application.Current;
        if (current?.Windows is null)
        {
            return null;
        }

        foreach (var window in current.Windows)
        {
            var page = window.Page;
            while (page is not null)
            {
                if (page.BindingContext is MainViewModel vm)
                {
                    return vm;
                }

                page = page switch
                {
                    Shell shell => shell.CurrentPage,
                    NavigationPage nav => nav.CurrentPage,
                    _ => null
                };
            }
        }

        return null;
    }

    private static string? MapKeyToToken(KeyEvent e)
    {
        switch (e.KeyCode)
        {
            case Keycode.Num0: case Keycode.Numpad0: return "0";
            case Keycode.Num1: case Keycode.Numpad1: return "1";
            case Keycode.Num2: case Keycode.Numpad2: return "2";
            case Keycode.Num3: case Keycode.Numpad3: return "3";
            case Keycode.Num4: case Keycode.Numpad4: return "4";
            case Keycode.Num5: case Keycode.Numpad5: return "5";
            case Keycode.Num6: case Keycode.Numpad6: return "6";
            case Keycode.Num7: case Keycode.Numpad7: return "7";
            case Keycode.Num8: case Keycode.Numpad8: return "8";
            case Keycode.Num9: case Keycode.Numpad9: return "9";
            case Keycode.Period: case Keycode.NumpadDot: return ".";
            case Keycode.Plus: case Keycode.NumpadAdd: return "+";
            case Keycode.Minus: case Keycode.NumpadSubtract: return "−";
            case Keycode.Star: case Keycode.NumpadMultiply: return "×";
            case Keycode.Slash: case Keycode.NumpadDivide: return "÷";
            case Keycode.Equals: case Keycode.NumpadEquals:
            case Keycode.Enter: case Keycode.NumpadEnter: return "=";
            case Keycode.Del: return "⌫";
            case Keycode.Escape: case Keycode.Clear: return "AC";
            case Keycode.LeftBracket: case Keycode.NumpadLeftParen: return "(";
            case Keycode.RightBracket: case Keycode.NumpadRightParen: return ")";
            case Keycode.NumpadComma: return ".";
        }

        if (e.UnicodeChar != 0)
        {
            var ch = (char)e.UnicodeChar;
            return ch switch
            {
                '+' => "+",
                '-' => "−",
                '*' => "×",
                '/' => "÷",
                '=' => "=",
                '(' => "(",
                ')' => ")",
                '.' => ".",
                '^' => "^",
                '%' => "%",
                _ => null
            };
        }

        return null;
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

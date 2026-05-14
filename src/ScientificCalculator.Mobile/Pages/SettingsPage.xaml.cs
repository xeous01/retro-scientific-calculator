using ScientificCalculator.Mobile.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ScientificCalculator.Mobile.Pages;

public partial class SettingsPage : ContentPage
{
    private const string SoundEnabledKey = "settings.sound.enabled";
    private readonly IThemeService themeService;
    private readonly ILocalizationService localizationService;
    private readonly IHapticService hapticService;
    private readonly INavigationService navigationService;
    private readonly IDialogService dialogService;
    private readonly List<ThemeOption> themeOptions;

    public SettingsPage()
    {
        InitializeComponent();
        var services = Application.Current?.Handler?.MauiContext?.Services;
        themeService = services?.GetRequiredService<IThemeService>() ?? new ThemeService();
        localizationService = services?.GetRequiredService<ILocalizationService>() ?? new LocalizationService();
        hapticService = services?.GetService<IHapticService>() ?? new HapticService();
        navigationService = services?.GetService<INavigationService>() ?? new ShellNavigationService();
        dialogService = services?.GetService<IDialogService>() ?? new DialogService(localizationService);
        themeOptions = themeService.Themes.Select(theme => new ThemeOption(theme, localizationService[$"Theme_{theme}"])).ToList();

        HapticSwitch.IsToggled = hapticService.IsEnabled;
        SoundSwitch.IsToggled = Preferences.Default.Get(SoundEnabledKey, false);
        ThemePicker.ItemsSource = themeOptions;
        ThemePicker.ItemDisplayBinding = new Binding(nameof(ThemeOption.Name));
        ThemePicker.SelectedItem = themeOptions.First(option => option.Theme == themeService.CurrentTheme);
        VersionLabel.Text = string.Format(
            localizationService["Settings_Version"],
            AppInfo.Current.VersionString,
            AppInfo.Current.BuildString);
    }

    private void HapticSwitch_Toggled(object? sender, ToggledEventArgs e) => SetHaptics(e.Value);

    private void SoundSwitch_Toggled(object? sender, ToggledEventArgs e) => Preferences.Default.Set(SoundEnabledKey, e.Value);

    private async void ProPreview_Clicked(object? sender, EventArgs e) => await ShowProRoadmapAsync();

    private async void PrivacyPolicy_Clicked(object? sender, EventArgs e) => await Launcher.Default.OpenAsync("https://example.com/retro-scientific-calculator/privacy");

    private async void UnitConverter_Clicked(object? sender, EventArgs e) => await navigationService.GoToAsync("units");

    private async void Statistics_Clicked(object? sender, EventArgs e) => await navigationService.GoToAsync("statistics");

    private void ThemePicker_SelectedIndexChanged(object? sender, EventArgs e) => ApplySelectedTheme();

    private void SetHaptics(bool isEnabled)
    {
        hapticService.IsEnabled = isEnabled;
        if (isEnabled)
        {
            hapticService.Light();
        }
    }

    private async Task ShowProRoadmapAsync()
    {
        await dialogService.AlertAsync(
            "Settings_Pro_Roadmap_Title",
            "Settings_Pro_Roadmap_Body");
    }

    private void ApplySelectedTheme()
    {
        if (ThemePicker.SelectedItem is not ThemeOption selectedTheme)
        {
            return;
        }

        themeService.ApplyTheme(selectedTheme.Theme);
    }

    private sealed record ThemeOption(CalculatorTheme Theme, string Name);
}

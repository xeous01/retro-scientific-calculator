using ScientificCalculator.Mobile.Services;

namespace ScientificCalculator.Mobile.Pages;

public partial class SettingsPage : ContentPage
{
    private const string SoundEnabledKey = "settings.sound.enabled";

    public SettingsPage()
    {
        InitializeComponent();
        HapticSwitch.IsToggled = HapticService.IsEnabled;
        SoundSwitch.IsToggled = Preferences.Default.Get(SoundEnabledKey, false);
        VersionLabel.Text = $"Version {AppInfo.Current.VersionString} ({AppInfo.Current.BuildString})";
    }

    private void HapticSwitch_Toggled(object? sender, ToggledEventArgs e)
    {
        HapticService.IsEnabled = e.Value;
        if (e.Value)
        {
            HapticService.Light();
        }
    }

    private void SoundSwitch_Toggled(object? sender, ToggledEventArgs e)
    {
        Preferences.Default.Set(SoundEnabledKey, e.Value);
    }

    private async void ProPreview_Clicked(object? sender, EventArgs e)
    {
        await DisplayAlert(
            "Pro roadmap",
            "Pro unlock will include unlimited history, CSV export, themes, unit conversion, statistics, graph, widget, and advanced scientific functions.",
            "OK");
    }

    private async void PrivacyPolicy_Clicked(object? sender, EventArgs e)
    {
        await Launcher.Default.OpenAsync("https://example.com/retro-scientific-calculator/privacy");
    }

    private async void UnitConverter_Clicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("units");
    }

    private async void Statistics_Clicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("statistics");
    }
}

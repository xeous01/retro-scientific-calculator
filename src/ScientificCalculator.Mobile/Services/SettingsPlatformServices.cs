using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile.Services;

public sealed class HapticSettingsAdapter(IHapticService hapticService) : IHapticSettings
{
    public bool IsEnabled
    {
        get => hapticService.IsEnabled;
        set => hapticService.IsEnabled = value;
    }

    public void Light()
    {
        hapticService.Light();
    }
}

public sealed class SoundSettings : ISoundSettings
{
    private const string SoundEnabledKey = "settings.sound.enabled";

    public bool IsEnabled
    {
        get => Preferences.Default.Get(SoundEnabledKey, false);
        set => Preferences.Default.Set(SoundEnabledKey, value);
    }
}

public sealed class SettingsDialog(IDialogService dialogService) : ISettingsDialog
{
    public Task ShowProRoadmapAsync()
    {
        return dialogService.AlertAsync("Settings_Pro_Roadmap_Title", "Settings_Pro_Roadmap_Body");
    }
}

public sealed class ExternalLauncher : IExternalLauncher
{
    public Task OpenAsync(string uri)
    {
        return Launcher.Default.OpenAsync(uri);
    }
}

public sealed class AppInfoService(ILocalizationService localizationService) : IAppInfoService
{
    public string VersionText => string.Format(
        localizationService["Settings_Version"],
        AppInfo.Current.VersionString,
        AppInfo.Current.BuildString);
}

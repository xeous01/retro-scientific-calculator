using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile.Services;

public sealed class HapticSettingsAdapter(IHapticService hapticService) : IHapticSettings
{
    public bool IsEnabled
    {
        get => hapticService.IsEnabled;
        set => hapticService.IsEnabled = value;
    }

    public int IntensityLevel
    {
        get => hapticService.IntensityLevel;
        set => hapticService.IntensityLevel = value;
    }

    public void Light()
    {
        hapticService.Light();
    }
}

public sealed class SoundSettings : ISoundSettings, ISoundService
{
    public bool IsEnabled
    {
        get => false;
        set { }
    }

    public int VolumeLevel
    {
        get => 0;
        set { }
    }

    public void Click()
    {
    }

    public void Error()
    {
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

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ScientificCalculator.Mobile.Services;
using System.Collections.ObjectModel;

namespace ScientificCalculator.Mobile.ViewModels;

public interface IHapticSettings
{
    bool IsEnabled { get; set; }

    void Light();
}

public interface ISoundSettings
{
    bool IsEnabled { get; set; }
}

public interface ISettingsDialog
{
    Task ShowProRoadmapAsync();
}

public interface IExternalLauncher
{
    Task OpenAsync(string uri);
}

public interface IAppInfoService
{
    string VersionText { get; }
}

public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly IThemeService themeService;
    private readonly IHapticSettings hapticSettings;
    private readonly ISoundSettings soundSettings;
    private readonly INavigationService navigationService;
    private readonly ISettingsDialog dialog;
    private readonly IExternalLauncher launcher;
    private readonly IMotionSettings? motionSettings;
    private bool syncingTheme;

    public SettingsViewModel(
        IThemeService themeService,
        IHapticSettings hapticSettings,
        ISoundSettings soundSettings,
        INavigationService navigationService,
        ISettingsDialog dialog,
        IExternalLauncher launcher,
        IAppInfoService appInfo,
        Func<string, string> localize,
        IMotionSettings? motionSettings = null)
    {
        this.themeService = themeService;
        this.hapticSettings = hapticSettings;
        this.soundSettings = soundSettings;
        this.navigationService = navigationService;
        this.dialog = dialog;
        this.launcher = launcher;
        this.motionSettings = motionSettings;
        HapticsEnabled = hapticSettings.IsEnabled;
        SoundEnabled = soundSettings.IsEnabled;
        ReduceMotion = motionSettings?.ReduceMotion ?? false;
        VersionText = appInfo.VersionText;

        foreach (var theme in themeService.Themes)
        {
            ThemeOptions.Add(new ThemeOption(theme, localize($"Theme_{theme}")));
        }

        syncingTheme = true;
        SelectedTheme = ThemeOptions.FirstOrDefault(option => option.Theme == themeService.CurrentTheme);
        syncingTheme = false;
    }

    [ObservableProperty]
    private bool hapticsEnabled;

    [ObservableProperty]
    private bool soundEnabled;

    [ObservableProperty]
    private bool reduceMotion;

    [ObservableProperty]
    private ThemeOption? selectedTheme;

    public string VersionText { get; }

    public ObservableCollection<ThemeOption> ThemeOptions { get; } = [];

    partial void OnHapticsEnabledChanged(bool value)
    {
        hapticSettings.IsEnabled = value;
        if (value)
        {
            hapticSettings.Light();
        }
    }

    partial void OnSoundEnabledChanged(bool value)
    {
        soundSettings.IsEnabled = value;
    }

    partial void OnReduceMotionChanged(bool value)
    {
        if (motionSettings is not null)
        {
            motionSettings.ReduceMotion = value;
        }
    }

    partial void OnSelectedThemeChanged(ThemeOption? value)
    {
        if (!syncingTheme && value is not null)
        {
            themeService.ApplyTheme(value.Theme);
        }
    }

    [RelayCommand]
    private Task ShowProRoadmap()
    {
        return dialog.ShowProRoadmapAsync();
    }

    [RelayCommand]
    private Task OpenPrivacyPolicy()
    {
        return launcher.OpenAsync("https://example.com/retro-scientific-calculator/privacy");
    }

    [RelayCommand]
    private Task OpenUnits()
    {
        return navigationService.GoToAsync("units");
    }

    [RelayCommand]
    private Task OpenStatistics()
    {
        return navigationService.GoToAsync("statistics");
    }

    [RelayCommand]
    private Task OpenGraph()
    {
        return navigationService.GoToAsync("graph");
    }
}

public sealed record ThemeOption(CalculatorTheme Theme, string Name);

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ScientificCalculator.Mobile.Services;
using System.Collections.ObjectModel;

namespace ScientificCalculator.Mobile.ViewModels;

public interface IHapticSettings
{
    bool IsEnabled { get; set; }

    int IntensityLevel { get; set; }

    void Light();
}

public interface ISoundSettings
{
    bool IsEnabled { get; set; }

    int VolumeLevel { get; set; }

    void Click();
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
    private bool syncingFeedbackLevels;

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
        syncingFeedbackLevels = true;
        HapticsEnabled = hapticSettings.IsEnabled;
        SoundEnabled = soundSettings.IsEnabled;
        HapticIntensityLevel = hapticSettings.IntensityLevel;
        SoundVolumeLevel = soundSettings.VolumeLevel;
        syncingFeedbackLevels = false;
        ReduceMotion = motionSettings?.ReduceMotion ?? false;
        VersionText = appInfo.VersionText;
        EditionBadgeText = AppEdition.IsPro ? "PRO" : "FREE";
        EditionSummary = AppEdition.IsPro ? "레트로 공학용 계산기 Pro" : "레트로 공학용 계산기 Free";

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
    private double hapticIntensityLevel;

    [ObservableProperty]
    private double soundVolumeLevel;

    [ObservableProperty]
    private bool reduceMotion;

    [ObservableProperty]
    private ThemeOption? selectedTheme;

    public string VersionText { get; }

    public bool IsPro => AppEdition.IsPro;

    public string EditionBadgeText { get; }

    public string EditionSummary { get; }

    public ObservableCollection<ThemeOption> ThemeOptions { get; } = [];

    partial void OnHapticsEnabledChanged(bool value)
    {
        hapticSettings.IsEnabled = value;
        HapticIntensityLevel = hapticSettings.IntensityLevel;
        if (value && !syncingFeedbackLevels)
        {
            hapticSettings.Light();
        }
    }

    partial void OnSoundEnabledChanged(bool value)
    {
        soundSettings.IsEnabled = value;
        SoundVolumeLevel = soundSettings.VolumeLevel;
        if (value && !syncingFeedbackLevels)
        {
            soundSettings.Click();
        }
    }

    partial void OnHapticIntensityLevelChanged(double value)
    {
        var level = NormalizeLevel(value);
        if (Math.Abs(value - level) > 0.01)
        {
            HapticIntensityLevel = level;
            return;
        }

        hapticSettings.IntensityLevel = level;
        HapticsEnabled = hapticSettings.IsEnabled;
        if (!syncingFeedbackLevels && level > 0)
        {
            hapticSettings.Light();
        }
    }

    partial void OnSoundVolumeLevelChanged(double value)
    {
        var level = NormalizeLevel(value);
        if (Math.Abs(value - level) > 0.01)
        {
            SoundVolumeLevel = level;
            return;
        }

        soundSettings.VolumeLevel = level;
        SoundEnabled = soundSettings.IsEnabled;
        if (!syncingFeedbackLevels && level > 0)
        {
            soundSettings.Click();
        }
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
        return launcher.OpenAsync("https://xeous01.github.io/retro-scientific-calculator/privacy-policy.html");
    }

    [RelayCommand]
    private Task OpenUnits()
    {
        return navigationService.GoToAsync("units");
    }

    [RelayCommand]
    private Task OpenCurrency()
    {
        return navigationService.GoToAsync("currency");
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

    [RelayCommand]
    private Task OpenProgrammer()
    {
        return navigationService.GoToAsync("programmer");
    }

    private static int NormalizeLevel(double value)
    {
        return Math.Clamp((int)Math.Round(value), 0, 10);
    }
}

public sealed record ThemeOption(CalculatorTheme Theme, string Name);

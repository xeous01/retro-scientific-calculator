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
    private const string SoundEnabledKey = "settings.sound.enabled";
    private const string SoundVolumeKey = "settings.sound.volume";
#if ANDROID
    private static readonly Lazy<Android.Media.SoundPool?> Pool = new(CreateSoundPool);
    private static readonly object SoundsLock = new();
    private static int clickSoundId;
    private static int errorSoundId;
#endif

    public bool IsEnabled
    {
        get => AppEdition.IsPro
            && VolumeLevel > 0
            && Preferences.Default.Get(SoundEnabledKey, AppEdition.DefaultSoundVolume > 0);
        set
        {
            Preferences.Default.Set(SoundEnabledKey, AppEdition.IsPro && value);
            if (!AppEdition.IsPro || !value)
            {
                VolumeLevel = 0;
            }
            else if (VolumeLevel == 0)
            {
                VolumeLevel = AppEdition.DefaultSoundVolume;
            }
        }
    }

    public int VolumeLevel
    {
        get => AppEdition.IsPro
            ? Math.Clamp(Preferences.Default.Get(SoundVolumeKey, AppEdition.DefaultSoundVolume), 0, 10)
            : 0;
        set
        {
            var level = AppEdition.IsPro ? Math.Clamp(value, 0, 10) : 0;
            Preferences.Default.Set(SoundVolumeKey, level);
            Preferences.Default.Set(SoundEnabledKey, AppEdition.IsPro && level > 0);
        }
    }

    public void Click()
    {
        PlayClick(false);
    }

    public void Error()
    {
        PlayClick(true);
    }

    private void PlayClick(bool isError)
    {
        if (!IsEnabled)
        {
            return;
        }

#if ANDROID
        try
        {
            var pool = Pool.Value;
            if (pool is null)
            {
                return;
            }

            EnsureSoundsLoaded(pool);
            var soundId = isError ? errorSoundId : clickSoundId;
            if (soundId <= 0)
            {
                return;
            }

            var volume = isError ? 0.58f : GetVolume(VolumeLevel);
            pool.Play(soundId, volume, volume, 1, 0, 1f);
        }
        catch
        {
        }
#endif
    }

#if ANDROID
    private static void EnsureSoundsLoaded(Android.Media.SoundPool pool)
    {
        lock (SoundsLock)
        {
            if (clickSoundId > 0 && errorSoundId > 0)
            {
                return;
            }

            clickSoundId = Load(pool, "sound_digital.wav");
            errorSoundId = Load(pool, "sound_error.wav");
        }
    }

    private static int Load(Android.Media.SoundPool pool, string fileName)
    {
        var assets = Android.App.Application.Context?.Assets;
        if (assets is null)
        {
            return 0;
        }

        using var descriptor = assets.OpenFd(fileName);
        if (descriptor is null)
        {
            return 0;
        }

        return pool.Load(descriptor, 1);
    }

    private static float GetVolume(int volumeLevel)
    {
        if (volumeLevel <= 0)
        {
            return 0f;
        }

        return 0.38f * Math.Clamp(volumeLevel, 0, 10) / 10f;
    }

    private static Android.Media.SoundPool? CreateSoundPool()
    {
        try
        {
            var attributesBuilder = new Android.Media.AudioAttributes.Builder();
            attributesBuilder.SetUsage(Android.Media.AudioUsageKind.AssistanceSonification);
            attributesBuilder.SetContentType(Android.Media.AudioContentType.Sonification);
            var attributes = attributesBuilder.Build();
            if (attributes is null)
            {
                return null;
            }

            var poolBuilder = new Android.Media.SoundPool.Builder();
            poolBuilder.SetMaxStreams(4);
            poolBuilder.SetAudioAttributes(attributes);
            return poolBuilder.Build();
        }
        catch
        {
            return null;
        }
    }
#endif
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

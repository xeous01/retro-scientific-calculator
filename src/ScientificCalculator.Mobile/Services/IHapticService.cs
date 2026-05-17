namespace ScientificCalculator.Mobile.Services;

public interface IHapticService
{
    bool IsEnabled { get; set; }

    int IntensityLevel { get; set; }

    void Light();

    void Medium();

    void Heavy();
}

public sealed class HapticService : IHapticService
{
    private const string HapticsEnabledKey = "settings.haptics.enabled";
    private const string HapticsIntensityKey = "settings.haptics.intensity";
    private const int DefaultIntensity = 5;

    public bool IsEnabled
    {
        get => IntensityLevel > 0 && Preferences.Default.Get(HapticsEnabledKey, true);
        set
        {
            Preferences.Default.Set(HapticsEnabledKey, value);
            if (!value)
            {
                IntensityLevel = 0;
            }
            else if (IntensityLevel == 0)
            {
                IntensityLevel = DefaultIntensity;
            }
        }
    }

    public int IntensityLevel
    {
        get => Math.Clamp(Preferences.Default.Get(HapticsIntensityKey, DefaultIntensity), 0, 10);
        set => Preferences.Default.Set(HapticsIntensityKey, Math.Clamp(value, 0, 10));
    }

    public void Light() => Perform(HapticFeedbackType.Click);

    public void Medium() => Perform(HapticFeedbackType.Click);

    public void Heavy() => Perform(HapticFeedbackType.LongPress);

    private void Perform(HapticFeedbackType type)
    {
        if (!IsEnabled)
        {
            return;
        }

        try
        {
            HapticFeedback.Default.Perform(type);
            PerformAndroidFallback(type, IntensityLevel);
        }
        catch (FeatureNotSupportedException)
        {
            PerformAndroidFallback(type, IntensityLevel);
        }
        catch (PermissionException)
        {
            PerformAndroidFallback(type, IntensityLevel);
        }
    }

    private static void PerformAndroidFallback(HapticFeedbackType type, int intensityLevel)
    {
#if ANDROID
        try
        {
            var feedback = type == HapticFeedbackType.LongPress
                ? Android.Views.FeedbackConstants.LongPress
                : Android.Views.FeedbackConstants.VirtualKey;
            Platform.CurrentActivity?.Window?.DecorView?.PerformHapticFeedback(feedback);
            VibrateDirect(type, intensityLevel);
        }
        catch
        {
            VibrateDirect(type, intensityLevel);
        }
#endif
    }

#if ANDROID
    private static void VibrateDirect(HapticFeedbackType type, int intensityLevel)
    {
        try
        {
            intensityLevel = Math.Clamp(intensityLevel, 0, 10);
            if (intensityLevel == 0)
            {
                return;
            }

            var duration = type == HapticFeedbackType.LongPress
                ? 70L + intensityLevel * 8L
                : 35L + intensityLevel * 5L;
            var amplitude = Math.Clamp(40 + intensityLevel * 21, 1, 255);
            var context = Platform.AppContext;
            Android.OS.Vibrator? vibrator = null;

            if (OperatingSystem.IsAndroidVersionAtLeast(31))
            {
                var manager = context.GetSystemService(Android.Content.Context.VibratorManagerService) as Android.OS.VibratorManager;
                vibrator = manager?.DefaultVibrator;
            }
            else
            {
                vibrator = context.GetSystemService(Android.Content.Context.VibratorService) as Android.OS.Vibrator;
            }

            if (vibrator is null || !vibrator.HasVibrator)
            {
                return;
            }

            if (OperatingSystem.IsAndroidVersionAtLeast(26))
            {
                var effect = Android.OS.VibrationEffect.CreateOneShot(duration, amplitude);
                vibrator.Vibrate(effect);
                return;
            }

#pragma warning disable CS0618
            vibrator.Vibrate(duration);
#pragma warning restore CS0618
        }
        catch
        {
        }
    }
#endif
}

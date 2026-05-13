namespace ScientificCalculator.Mobile.Services;

public static class HapticService
{
    private const string HapticsEnabledKey = "settings.haptics.enabled";

    public static bool IsEnabled
    {
        get => Preferences.Default.Get(HapticsEnabledKey, true);
        set => Preferences.Default.Set(HapticsEnabledKey, value);
    }

    public static void Light()
    {
        if (!IsEnabled)
        {
            return;
        }

        try
        {
            HapticFeedback.Default.Perform(HapticFeedbackType.Click);
        }
        catch (FeatureNotSupportedException)
        {
        }
        catch (PermissionException)
        {
        }
    }
}

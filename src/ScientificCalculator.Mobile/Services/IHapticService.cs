namespace ScientificCalculator.Mobile.Services;

public interface IHapticService
{
    bool IsEnabled { get; set; }

    void Light();
}

public sealed class HapticService : IHapticService
{
    private const string HapticsEnabledKey = "settings.haptics.enabled";

    public bool IsEnabled
    {
        get => Preferences.Default.Get(HapticsEnabledKey, true);
        set => Preferences.Default.Set(HapticsEnabledKey, value);
    }

    public void Light()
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

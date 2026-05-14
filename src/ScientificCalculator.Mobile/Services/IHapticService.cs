namespace ScientificCalculator.Mobile.Services;

public interface IHapticService
{
    bool IsEnabled { get; set; }

    void Light();

    void Medium();

    void Heavy();
}

public sealed class HapticService : IHapticService
{
    private const string HapticsEnabledKey = "settings.haptics.enabled";

    public bool IsEnabled
    {
        get => Preferences.Default.Get(HapticsEnabledKey, true);
        set => Preferences.Default.Set(HapticsEnabledKey, value);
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
        }
        catch (FeatureNotSupportedException)
        {
        }
        catch (PermissionException)
        {
        }
    }
}

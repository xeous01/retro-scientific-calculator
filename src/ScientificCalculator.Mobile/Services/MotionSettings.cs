namespace ScientificCalculator.Mobile.Services;

public sealed class MotionSettings : IMotionSettings
{
    private const string ReduceMotionKey = "settings.motion.reduce";

    public bool ReduceMotion
    {
        get => Preferences.Default.Get(ReduceMotionKey, false);
        set => Preferences.Default.Set(ReduceMotionKey, value);
    }
}

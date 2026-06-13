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
    public bool IsEnabled
    {
        get => false;
        set { }
    }

    public int IntensityLevel
    {
        get => 0;
        set { }
    }

    public void Light() => Perform(HapticFeedbackType.Click);

    public void Medium() => Perform(HapticFeedbackType.Click);

    public void Heavy() => Perform(HapticFeedbackType.LongPress);

    private static void Perform(HapticFeedbackType type)
    {
        return;
    }
}

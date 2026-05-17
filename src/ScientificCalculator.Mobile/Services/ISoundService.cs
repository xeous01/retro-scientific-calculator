namespace ScientificCalculator.Mobile.Services;

public interface ISoundService
{
    bool IsEnabled { get; set; }

    int VolumeLevel { get; set; }

    void Click();

    void Error();
}

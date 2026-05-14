namespace ScientificCalculator.Mobile.Services;

public interface ILocalizationService
{
    string this[string key] { get; }
}

namespace ScientificCalculator.Mobile.Services;

public interface IDialogService
{
    Task AlertAsync(string titleKey, string messageKey, string acceptKey = "Action_OK");

    Task<bool> ConfirmAsync(string titleKey, string messageKey, string acceptKey, string cancelKey);

    Task<string?> PromptAsync(
        string titleKey,
        string message,
        string acceptKey,
        string cancelKey,
        string placeholderKey,
        string? initialValue,
        int maxLength,
        Keyboard keyboard);
}

public sealed class DialogService(ILocalizationService localizationService) : IDialogService
{
    public async Task AlertAsync(string titleKey, string messageKey, string acceptKey = "Action_OK")
    {
        await GetMainPage().DisplayAlert(
            localizationService[titleKey],
            localizationService[messageKey],
            localizationService[acceptKey]);
    }

    public Task<bool> ConfirmAsync(string titleKey, string messageKey, string acceptKey, string cancelKey)
    {
        return GetMainPage().DisplayAlert(
            localizationService[titleKey],
            localizationService[messageKey],
            localizationService[acceptKey],
            localizationService[cancelKey]);
    }

    public Task<string?> PromptAsync(
        string titleKey,
        string message,
        string acceptKey,
        string cancelKey,
        string placeholderKey,
        string? initialValue,
        int maxLength,
        Keyboard keyboard)
    {
        return GetMainPage().DisplayPromptAsync(
            localizationService[titleKey],
            message,
            accept: localizationService[acceptKey],
            cancel: localizationService[cancelKey],
            placeholder: localizationService[placeholderKey],
            initialValue: initialValue,
            maxLength: maxLength,
            keyboard: keyboard);
    }

    private static Page GetMainPage()
    {
        return Application.Current?.Windows.FirstOrDefault()?.Page
            ?? throw new InvalidOperationException("No active application page is available.");
    }
}

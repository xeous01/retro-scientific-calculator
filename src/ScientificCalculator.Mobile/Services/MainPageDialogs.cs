using Calculator.Core;
using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile.Services;

public sealed class MainPageDialogs(IDialogService dialogService, ILocalizationService localizationService) : IMainPageDialogs
{
    public Task<bool> ConfirmClearHistoryAsync()
    {
        return dialogService.ConfirmAsync(
            "Confirm_ClearHistory_Title",
            "Confirm_ClearHistory_Body",
            "Action_Clear",
            "Action_Cancel");
    }

    public Task<string?> EditCurrentMemoAsync(string message, string initialValue)
    {
        return dialogService.PromptAsync(
            "Memo_CurrentTitle",
            string.IsNullOrWhiteSpace(message) ? localizationService["Memo_CurrentDefaultMessage"] : message,
            acceptKey: "Action_Save",
            cancelKey: "Action_Cancel",
            placeholderKey: "Memo_CurrentPlaceholder",
            initialValue: initialValue,
            maxLength: 200,
            keyboard: Keyboard.Text);
    }

    public Task<string?> EditHistoryNoteAsync(StandardHistoryEntry entry)
    {
        return dialogService.PromptAsync(
            "Memo_Title",
            entry.Display,
            acceptKey: "Action_Save",
            cancelKey: "Action_Cancel",
            placeholderKey: "Memo_Placeholder",
            initialValue: entry.Note,
            maxLength: 200,
            keyboard: Keyboard.Text);
    }

    public Task<string?> PickToolAsync()
    {
        return dialogService.ActionSheetAsync(
            "Tools_MenuTitle",
            "Action_Cancel",
            "Tools_UnitConverter",
            "Tools_Statistics",
            "Tools_Graph");
    }
}

using Microsoft.Maui.ApplicationModel.DataTransfer;

namespace ScientificCalculator.Mobile.Services;

public sealed class ClipboardService : IClipboardService
{
    public Task SetTextAsync(string text)
    {
        return Clipboard.Default.SetTextAsync(text);
    }

    public Task<string?> GetTextAsync()
    {
        return Clipboard.Default.HasText ? Clipboard.Default.GetTextAsync() : Task.FromResult<string?>(null);
    }
}

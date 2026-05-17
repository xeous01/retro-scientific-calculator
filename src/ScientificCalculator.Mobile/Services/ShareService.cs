namespace ScientificCalculator.Mobile.Services;

public sealed class ShareService : IShareService
{
    public async Task ShareFileAsync(string filePath, string title)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            return;
        }

        await Share.RequestAsync(new ShareFileRequest
        {
            Title = title,
            File = new ShareFile(filePath)
        });
    }
}

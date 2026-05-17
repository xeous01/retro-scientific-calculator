namespace ScientificCalculator.Mobile.Services;

public interface IShareService
{
    Task ShareFileAsync(string filePath, string title);
}

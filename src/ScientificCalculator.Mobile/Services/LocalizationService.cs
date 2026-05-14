using System.Globalization;
using System.Reflection;
using System.Resources;

namespace ScientificCalculator.Mobile.Services;

public sealed class LocalizationService : ILocalizationService
{
    private readonly ResourceManager resourceManager = new(
        "ScientificCalculator.Mobile.Resources.Strings.AppResources",
        Assembly.GetExecutingAssembly());

    public string this[string key] => resourceManager.GetString(key, CultureInfo.CurrentUICulture) ?? key;
}

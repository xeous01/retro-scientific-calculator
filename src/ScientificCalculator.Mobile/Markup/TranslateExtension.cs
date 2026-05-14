using System.Globalization;
using System.Reflection;
using System.Resources;

namespace ScientificCalculator.Mobile.Markup;

[ContentProperty(nameof(Key))]
[AcceptEmptyServiceProvider]
public sealed class TranslateExtension : IMarkupExtension
{
    private readonly ResourceManager resourceManager = new(
        "ScientificCalculator.Mobile.Resources.Strings.AppResources",
        Assembly.GetExecutingAssembly());

    public string Key { get; set; } = string.Empty;

    public object ProvideValue(IServiceProvider serviceProvider)
    {
        return resourceManager.GetString(Key, CultureInfo.CurrentUICulture) ?? Key;
    }
}

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Xml.Linq;

namespace ScientificCalculator.Mobile.Tests.Layout;

// MainPage.xaml에 박혀 있는 정적 dp(인라인 sizing 속성 + VisualState Setter)를
// 결정적인 순서로 추출해 JSON 스냅샷으로 만든다. 단계 1.5에서 한 번 베이스라인을
// 잠그고, 단계 2~6에서 XAML을 ViewModel 바인딩으로 옮길 때 옮긴 값이 한 글자라도
// 어긋나면 테스트가 즉시 fail 하도록 하기 위한 안전망이다.
internal static class XamlBaselineExtractor
{
    // 인라인 sizing 으로 간주할 속성 화이트리스트. 이 속성들의 값이 마크업 확장
    // ("{StaticResource ...}", "{Binding ...}", "{DynamicResource ...}")이 아니면
    // 스냅샷에 기록한다.
    private static readonly HashSet<string> InlineSizingProperties = new(StringComparer.Ordinal)
    {
        "HeightRequest",
        "WidthRequest",
        "MinimumHeightRequest",
        "MinimumWidthRequest",
        "MaximumHeightRequest",
        "MaximumWidthRequest",
        "RowDefinitions",
        "ColumnDefinitions",
        "RowSpacing",
        "ColumnSpacing",
        "Spacing",
        "Padding",
        "Margin",
        "StrokeThickness",
        "BorderWidth",
        "TranslationX",
        "TranslationY",
        "FontSize",
        "CornerRadius",
    };

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static XamlBaselineSnapshot Extract(string xamlPath)
    {
        var document = XDocument.Load(xamlPath, LoadOptions.None);

        var inlineProperties = new List<InlineSizingEntry>();
        var setters = new List<VisualStateSetterEntry>();

        foreach (var element in document.Descendants())
        {
            CollectInline(element, inlineProperties);
        }

        foreach (var setter in document.Descendants()
                     .Where(e => e.Name.LocalName == "Setter"))
        {
            CollectSetter(setter, setters);
        }

        inlineProperties.Sort(static (a, b) =>
        {
            var byName = string.CompareOrdinal(a.Name, b.Name);
            if (byName != 0)
            {
                return byName;
            }

            var byProp = string.CompareOrdinal(a.Property, b.Property);
            return byProp != 0 ? byProp : string.CompareOrdinal(a.Value, b.Value);
        });

        setters.Sort(static (a, b) =>
        {
            var byGroup = string.CompareOrdinal(a.Group, b.Group);
            if (byGroup != 0)
            {
                return byGroup;
            }

            var byState = string.CompareOrdinal(a.State, b.State);
            if (byState != 0)
            {
                return byState;
            }

            var byTarget = string.CompareOrdinal(a.Target, b.Target);
            if (byTarget != 0)
            {
                return byTarget;
            }

            var byProp = string.CompareOrdinal(a.Property, b.Property);
            return byProp != 0 ? byProp : string.CompareOrdinal(a.Value, b.Value);
        });

        return new XamlBaselineSnapshot(
            Version: 1,
            Source: "src/ScientificCalculator.Mobile/MainPage.xaml",
            S22UltraPortraitWidthDp: 411.0,
            S22UltraPortraitHeightDp: 882.0,
            S22UltraLandscapeWidthDp: 882.0,
            S22UltraLandscapeHeightDp: 411.0,
            InlineSizing: inlineProperties,
            VisualStateSetters: setters);
    }

    public static string Serialize(XamlBaselineSnapshot snapshot)
    {
        return JsonSerializer.Serialize(snapshot, JsonOptions);
    }

    public static XamlBaselineSnapshot Deserialize(string json)
    {
        var snapshot = JsonSerializer.Deserialize<XamlBaselineSnapshot>(json, JsonOptions);
        if (snapshot is null)
        {
            throw new InvalidOperationException("BaselineSnapshot.json 역직렬화 결과가 null이다.");
        }

        return snapshot;
    }

    private static void CollectInline(XElement element, List<InlineSizingEntry> sink)
    {
        var name = GetAttributeIgnoringNamespace(element, "Name");
        if (string.IsNullOrEmpty(name))
        {
            // x:Name이 없는 요소는 단계 2~6에서 ViewModel 바인딩 대상이 되기 어렵다.
            // 안전망에 잡혀야 하는 값들은 모두 named 요소에 있다고 가정한다.
            return;
        }

        foreach (var attribute in element.Attributes())
        {
            var attributeName = attribute.Name.LocalName;
            if (!InlineSizingProperties.Contains(attributeName))
            {
                continue;
            }

            if (LooksLikeMarkupExtension(attribute.Value))
            {
                continue;
            }

            sink.Add(new InlineSizingEntry(
                Name: name!,
                Property: attributeName,
                Value: attribute.Value));
        }
    }

    private static void CollectSetter(XElement setter, List<VisualStateSetterEntry> sink)
    {
        var (groupName, stateName) = FindOwningGroupAndState(setter);
        if (groupName is null || stateName is null)
        {
            // VisualState 밖의 Setter (Style 안 등)는 layout 안전망 범위가 아니다.
            return;
        }

        var target = GetAttributeIgnoringNamespace(setter, "TargetName") ?? string.Empty;
        var property = GetAttributeIgnoringNamespace(setter, "Property") ?? string.Empty;
        var value = GetAttributeIgnoringNamespace(setter, "Value");

        if (value is null || LooksLikeMarkupExtension(value))
        {
            return;
        }

        sink.Add(new VisualStateSetterEntry(
            Group: groupName,
            State: stateName,
            Target: target,
            Property: property,
            Value: value));
    }

    private static (string? Group, string? State) FindOwningGroupAndState(XElement setter)
    {
        string? state = null;
        string? group = null;

        for (var ancestor = setter.Parent; ancestor is not null; ancestor = ancestor.Parent)
        {
            if (state is null && ancestor.Name.LocalName == "VisualState")
            {
                state = GetAttributeIgnoringNamespace(ancestor, "Name");
            }
            else if (group is null && ancestor.Name.LocalName == "VisualStateGroup")
            {
                group = GetAttributeIgnoringNamespace(ancestor, "Name");
                break;
            }
        }

        return (group, state);
    }

    private static string? GetAttributeIgnoringNamespace(XElement element, string localName)
    {
        return element.Attributes()
            .FirstOrDefault(a => a.Name.LocalName == localName)
            ?.Value;
    }

    private static bool LooksLikeMarkupExtension(string value)
    {
        var trimmed = value.AsSpan().TrimStart();
        return trimmed.Length > 0 && trimmed[0] == '{';
    }
}

internal sealed record XamlBaselineSnapshot(
    int Version,
    string Source,
    double S22UltraPortraitWidthDp,
    double S22UltraPortraitHeightDp,
    double S22UltraLandscapeWidthDp,
    double S22UltraLandscapeHeightDp,
    List<InlineSizingEntry> InlineSizing,
    List<VisualStateSetterEntry> VisualStateSetters);

internal sealed record InlineSizingEntry(string Name, string Property, string Value);

internal sealed record VisualStateSetterEntry(
    string Group,
    string State,
    string Target,
    string Property,
    string Value);

using System.Globalization;
using System.Reflection;
using ScientificCalculator.Mobile.Services;

namespace ScientificCalculator.Mobile.Tests.Layout;

// S22UltraSizing의 dp 상수 ↔ BaselineSnapshot.json 사이를 자동 비교한다.
//
// 단계 1.5에서는 S22UltraSizing이 화면 baseline 4개만 들고 있고, 단계 2~6에서
// XAML 정적 dp가 옮겨질 때마다 이 목록(SnapshotBindings)에 한 줄씩 추가하면
// 옮긴 값이 한 글자라도 어긋날 경우 즉시 fail 한다.
//
// SnapshotBindings 한 줄 = (S22UltraSizing의 상수 이름, snapshot에서의 위치).
// snapshot 위치는 "VisualState 그룹/상태/대상/속성" 또는 "Inline 이름/속성".
public sealed class S22UltraSizingTests
{
    [Fact]
    public void ScreenBaselineMatchesS22UltraConstants()
    {
        Assert.Equal(411.0, S22UltraSizing.PortraitWidthDp);
        Assert.Equal(882.0, S22UltraSizing.PortraitHeightDp);
        Assert.Equal(882.0, S22UltraSizing.LandscapeWidthDp);
        Assert.Equal(411.0, S22UltraSizing.LandscapeHeightDp);
    }

    [Fact]
    public void AllDeclaredConstantsMatchBaselineSnapshot()
    {
        var snapshot = LoadSnapshot();

        foreach (var binding in SnapshotBindings)
        {
            var expected = binding.LookupExpected(snapshot);
            Assert.True(
                NumbersAreEqual(binding.ActualValue, expected),
                $"S22UltraSizing.{binding.ConstantName} = {Format(binding.ActualValue)} 인데 " +
                $"BaselineSnapshot.json의 {binding.LocationDescription} 값 \"{expected}\"과 일치하지 않는다. " +
                "XAML 정적 dp를 ViewModel 바인딩으로 옮기는 도중 오타가 났을 가능성이 크다.");
        }
    }

    // 단계 2~6에서 S22UltraSizing에 dp 상수를 한 줄 추가할 때마다 여기에도 한 줄씩
    // 추가한다. 예:
    //
    //   new SnapshotBinding(
    //       constantName: nameof(S22UltraSizing.PortraitScientificDisplayHeightDp),
    //       actualValue:  S22UltraSizing.PortraitScientificDisplayHeightDp,
    //       lookup:       s => FirstTokenOfSetter(s, "PortraitBasicButtonsScientificReset",
    //                                                "CalculatorContent", "RowDefinitions"),
    //       locationDescription: "VisualState PortraitBasicButtonsScientificReset.CalculatorContent.RowDefinitions[0]"),
    //
    // 단계 2.1 (2026-05-25): Portrait 메모리 행 높이가 MainPage.xaml에서 S22UltraSizing 으로 이전됨.
    private static readonly SnapshotBinding[] SnapshotBindings =
    [
        new SnapshotBinding(
            ConstantName: nameof(S22UltraSizing.PortraitMemoryRowHeightDp),
            ActualValue:  S22UltraSizing.PortraitMemoryRowHeightDp,
            Lookup:       s => TokenOfSetter(s, "Portrait", "CalculatorContent", "RowDefinitions", index: 2),
            LocationDescription: "VisualState Portrait.CalculatorContent.RowDefinitions[2]"),
    ];

    private static XamlBaselineSnapshot LoadSnapshot()
    {
        var path = FindRepoFile("tests/ScientificCalculator.Mobile.Tests/Layout/BaselineSnapshot.json");
        var json = File.ReadAllText(path);
        return XamlBaselineExtractor.Deserialize(json);
    }

    private static bool NumbersAreEqual(double actual, string expected)
    {
        if (double.TryParse(expected, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
        {
            return Math.Abs(parsed - actual) < 1e-9;
        }

        return false;
    }

    private static string Format(double value) =>
        value.ToString("0.######", CultureInfo.InvariantCulture);

    private static string FindRepoFile(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"저장소 루트에서 {relativePath}를 찾지 못했다.");
    }

#pragma warning disable IDE0051 // 단계 2~6 SnapshotBindings에서 사용될 헬퍼.
    private static string FirstTokenOfSetter(XamlBaselineSnapshot snapshot, string state, string target, string property) =>
        TokenOfSetter(snapshot, state, target, property, index: 0);

    private static string TokenOfSetter(XamlBaselineSnapshot snapshot, string state, string target, string property, int index)
    {
        var setter = snapshot.VisualStateSetters.SingleOrDefault(s =>
            s.State == state && s.Target == target && s.Property == property);
        if (setter is null)
        {
            throw new InvalidOperationException(
                $"BaselineSnapshot.json에서 VisualState[{state}].{target}.{property} 항목을 찾지 못했다.");
        }

        var tokens = setter.Value.Split(',');
        if (index < 0 || index >= tokens.Length)
        {
            throw new InvalidOperationException(
                $"{state}.{target}.{property}의 토큰 인덱스 {index}가 범위를 벗어났다 (길이 {tokens.Length}).");
        }

        return tokens[index];
    }

    private static string SetterValue(XamlBaselineSnapshot snapshot, string state, string target, string property)
    {
        var setter = snapshot.VisualStateSetters.SingleOrDefault(s =>
            s.State == state && s.Target == target && s.Property == property);
        if (setter is null)
        {
            throw new InvalidOperationException(
                $"BaselineSnapshot.json에서 VisualState[{state}].{target}.{property} 항목을 찾지 못했다.");
        }

        return setter.Value;
    }

    private static string InlineValue(XamlBaselineSnapshot snapshot, string elementName, string property)
    {
        var entry = snapshot.InlineSizing.SingleOrDefault(e =>
            e.Name == elementName && e.Property == property);
        if (entry is null)
        {
            throw new InvalidOperationException(
                $"BaselineSnapshot.json에서 inline[{elementName}].{property} 항목을 찾지 못했다.");
        }

        return entry.Value;
    }
#pragma warning restore IDE0051

    private sealed record SnapshotBinding(
        string ConstantName,
        double ActualValue,
        Func<XamlBaselineSnapshot, string> Lookup,
        string LocationDescription)
    {
        public string LookupExpected(XamlBaselineSnapshot snapshot) => Lookup(snapshot);
    }
}

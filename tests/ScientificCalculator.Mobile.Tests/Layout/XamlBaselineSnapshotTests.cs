using System.Text;

namespace ScientificCalculator.Mobile.Tests.Layout;

// 단계 1.5 — XAML 정적 dp 안전망.
//
// 첫 실행 시 committed BaselineSnapshot.json이 없거나 환경 변수
// UPDATE_BASELINE_SNAPSHOT=1이 설정되면 현재 XAML에서 추출한 결과로 파일을 다시
// 쓰고 통과한다. 이후 실행에서는 현재 XAML 추출 결과가 committed 스냅샷과 한 글자라도
// 다르면 실패한다. 단계 2~6에서 XAML 숫자를 ViewModel 바인딩으로 옮길 때 이 게이트가
// "옮기다 오타" 회귀를 사람 캡처 없이 잡아준다.
public sealed class XamlBaselineSnapshotTests
{
    [Fact]
    public void CommittedSnapshotMatchesCurrentXaml()
    {
        var xamlPath = FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml");
        var snapshotPath = ResolveSnapshotPath();

        var current = XamlBaselineExtractor.Extract(xamlPath);
        var currentJson = XamlBaselineExtractor.Serialize(current);

        if (!File.Exists(snapshotPath) || ShouldUpdateBaseline())
        {
            Directory.CreateDirectory(Path.GetDirectoryName(snapshotPath)!);
            File.WriteAllText(snapshotPath, currentJson, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            // 첫 부트스트랩 / 명시적 갱신은 통과시키되, CI에서 우연히 갱신되지 않도록
            // 환경 변수가 켜져 있을 때만 통과로 간주한다. 첫 부트스트랩에서는 곧바로
            // 통과한다(파일이 없으니 비교할 대상이 없다).
            Assert.True(File.Exists(snapshotPath), $"BaselineSnapshot.json 생성 실패: {snapshotPath}");
            return;
        }

        var committedJson = File.ReadAllText(snapshotPath);

        // 텍스트 비교를 먼저 해서 가장 쉬운 오타도 잡는다.
        if (!string.Equals(NormalizeNewlines(committedJson), NormalizeNewlines(currentJson), StringComparison.Ordinal))
        {
            var diff = BuildDiffMessage(committedJson, currentJson);
            Assert.Fail(
                "MainPage.xaml의 정적 dp가 committed BaselineSnapshot.json과 다르다. " +
                "의도된 변경이면 환경 변수 UPDATE_BASELINE_SNAPSHOT=1을 켜고 테스트를 한 번 더 실행해 " +
                $"스냅샷을 갱신한 뒤 커밋한다. 경로: {snapshotPath}\n{diff}");
        }
    }

    [Fact]
    public void ExtractorCapturesS22UltraBaselineScreenSize()
    {
        var xamlPath = FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml");
        var snapshot = XamlBaselineExtractor.Extract(xamlPath);

        Assert.Equal(411.0, snapshot.S22UltraPortraitWidthDp);
        Assert.Equal(882.0, snapshot.S22UltraPortraitHeightDp);
        Assert.Equal(882.0, snapshot.S22UltraLandscapeWidthDp);
        Assert.Equal(411.0, snapshot.S22UltraLandscapeHeightDp);
    }

    [Fact]
    public void ExtractorSkipsMarkupExtensionValues()
    {
        var xamlPath = FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml");
        var snapshot = XamlBaselineExtractor.Extract(xamlPath);

        Assert.DoesNotContain(
            snapshot.InlineSizing,
            entry => entry.Value.StartsWith("{", StringComparison.Ordinal));
        Assert.DoesNotContain(
            snapshot.VisualStateSetters,
            entry => entry.Value.StartsWith("{", StringComparison.Ordinal));
    }

    [Fact]
    public void ExtractorCapturesKnownPortraitScientificRowDefinitions()
    {
        var xamlPath = FindRepoFile("src/ScientificCalculator.Mobile/MainPage.xaml");
        var snapshot = XamlBaselineExtractor.Extract(xamlPath);

        var setter = snapshot.VisualStateSetters.SingleOrDefault(s =>
            s.State == "PortraitBasicButtonsScientificReset" &&
            s.Target == "CalculatorContent" &&
            s.Property == "RowDefinitions");

        Assert.NotNull(setter);
        // 2026-05-26: 메모리 행을 KeypadGrid Row 0으로 흡수하면서 CalculatorContent의
        // 메모리 슬롯(이전 44dp)이 제거됨. 4행 구조 (LCD/툴바/sci-panel Auto/keypad *).
        Assert.Equal("208,48,Auto,*", setter!.Value);
    }

    private static bool ShouldUpdateBaseline()
    {
        var raw = Environment.GetEnvironmentVariable("UPDATE_BASELINE_SNAPSHOT");
        return !string.IsNullOrEmpty(raw)
            && (raw == "1" || raw.Equals("true", StringComparison.OrdinalIgnoreCase));
    }

    private static string ResolveSnapshotPath()
    {
        // 우선 committed 위치 (저장소 안). 없으면 동일 경로에 새로 만든다.
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(
                directory.FullName,
                "tests",
                "ScientificCalculator.Mobile.Tests",
                "Layout",
                "BaselineSnapshot.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            if (Directory.Exists(Path.Combine(directory.FullName, ".git")))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(
            "BaselineSnapshot.json 위치를 결정할 수 없다 — 저장소 루트(.git)를 찾지 못했다.");
    }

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

    private static string NormalizeNewlines(string value) =>
        value.Replace("\r\n", "\n").Replace("\r", "\n");

    private static string BuildDiffMessage(string committed, string current)
    {
        var committedLines = NormalizeNewlines(committed).Split('\n');
        var currentLines = NormalizeNewlines(current).Split('\n');
        var max = Math.Max(committedLines.Length, currentLines.Length);
        var sb = new StringBuilder();
        var shown = 0;
        for (var i = 0; i < max && shown < 20; i++)
        {
            var c = i < committedLines.Length ? committedLines[i] : "<없음>";
            var n = i < currentLines.Length ? currentLines[i] : "<없음>";
            if (!string.Equals(c, n, StringComparison.Ordinal))
            {
                sb.AppendLine($"  line {i + 1}");
                sb.AppendLine($"    committed: {c}");
                sb.AppendLine($"    current  : {n}");
                shown++;
            }
        }

        if (shown == 0)
        {
            sb.AppendLine("  (텍스트 길이만 다름)");
        }

        return sb.ToString();
    }
}

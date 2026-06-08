using System.Globalization;
using System.Text.Json.Nodes;

namespace ScientificCalculator.Mobile.Tests.Layout;

// Tier 0 Geometry Oracle v1 backtest.
//
// 이 테스트는 Android 픽셀 캡처를 대체하지 않는다. 현재 v1은 생산 코드가 만든
// LayoutSpecSnapshot 값을 분석 JSON의 기하 gap 계열과 역검증해, 에뮬레이터를 띄우기
// 전에 실패 가능성이 큰 후보를 거르는 보조 게이트다.
public sealed class LayoutOracleBacktestTests
{
    private const double TrustedGapToleranceDp = 1.2;
    private const string CorpusPath = "docs/quality/ui-evidence/2026-06-06/android-device-matrix-analysis.json";
    private const string SnapshotPath = "tests/ScientificCalculator.Mobile.Tests/Layout/LayoutSpecSnapshot.json";

    [Fact]
    public void LayoutOracleTrustedGeometryBacktestStaysWithinTolerance()
    {
        var snapshot = ReadJson(SnapshotPath);
        var analysis = ReadJson(CorpusPath);
        var failures = new List<string>();
        var compared = 0;

        foreach (var capture in analysis["captures"]!.AsArray())
        {
            if (capture is null || IsUnsupported(capture) || capture["metrics"] is null)
            {
                continue;
            }

            var state = FindState(snapshot, capture);
            if (state is null || state["unsupportedByPolicy"]!.GetValue<bool>())
            {
                continue;
            }

            compared += CompareTrustedGap(
                capture,
                state,
                "representativeColumnGapDp",
                "keypadColumnGap",
                failures);
            compared += CompareTrustedGap(
                capture,
                state,
                "representativeRowGapDp",
                "keypadRowGap",
                failures);
        }

        Assert.True(compared > 0, "Layout Oracle backtest 비교 대상이 없다.");
        Assert.True(
            failures.Count == 0,
            "Geometry Oracle v1 trusted gap backtest가 허용 오차를 넘었다.\n"
            + string.Join(Environment.NewLine, failures.Take(30)));
    }

    [Fact]
    public void LayoutOracleV1DoesNotClaimInkOrDividerPixelCoverage()
    {
        var trustedMetrics = new[]
        {
            "representativeColumnGapDp",
            "representativeRowGapDp"
        };

        Assert.DoesNotContain(trustedMetrics, metric => metric.Contains("Ink", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(trustedMetrics, metric => metric.Contains("Divider", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(trustedMetrics, metric => metric.Contains("ResultTop", StringComparison.OrdinalIgnoreCase));
    }

    private static int CompareTrustedGap(
        JsonNode capture,
        JsonNode state,
        string actualMetricName,
        string oracleMetricName,
        List<string> failures)
    {
        var metrics = capture["metrics"]!;
        if (metrics[actualMetricName] is null || state[oracleMetricName] is null)
        {
            return 0;
        }

        var actual = metrics[actualMetricName]!.GetValue<double>();
        var oracle = state[oracleMetricName]!.GetValue<double>();
        var delta = Math.Abs(actual - oracle);
        if (delta > TrustedGapToleranceDp)
        {
            failures.Add(
                FormattableString.Invariant(
                    $"{CaptureLabel(capture)} {actualMetricName}: actual={actual:0.###}dp oracle={oracle:0.###}dp delta={delta:0.###}dp"));
        }

        return 1;
    }

    private static JsonNode? FindState(JsonNode snapshot, JsonNode capture)
    {
        var slug = capture["slug"]!.GetValue<string>();
        var stateName = StateName(
            capture["orientation"]!.GetValue<string>(),
            capture["mode"]!.GetValue<string>());

        var device = snapshot["devices"]!.AsArray()
            .FirstOrDefault(candidate => candidate?["slug"]?.GetValue<string>() == slug);

        return device?["states"]!.AsArray()
            .FirstOrDefault(candidate => candidate?["state"]?.GetValue<string>() == stateName);
    }

    private static string StateName(string orientation, string mode) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{orientation}{(mode == "sci" ? "Sci" : "Basic")}");

    private static bool IsUnsupported(JsonNode capture) =>
        string.Equals(capture["overall"]?.GetValue<string>(), "UNSUPPORTED", StringComparison.OrdinalIgnoreCase)
        || string.Equals(capture["overall"]?.GetValue<string>(), "unsupported_by_policy", StringComparison.OrdinalIgnoreCase);

    private static string CaptureLabel(JsonNode capture) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"{capture["slug"]!.GetValue<string>()}/{capture["mode"]!.GetValue<string>()}/{capture["orientation"]!.GetValue<string>()}");

    private static JsonNode ReadJson(string relativePath)
    {
        var path = FindRepoFile(relativePath);
        var json = File.ReadAllText(path);
        return JsonNode.Parse(json) ?? throw new InvalidOperationException($"{relativePath} 파싱 결과가 비어 있다.");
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

            if (Directory.Exists(Path.Combine(directory.FullName, ".git")))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"저장소 루트에서 {relativePath}를 찾지 못했다.");
    }
}

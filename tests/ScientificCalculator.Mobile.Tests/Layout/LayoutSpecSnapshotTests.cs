using System.Text;
using System.Text.Json;
using Calculator.Core;
using ScientificCalculator.Mobile.Services;
using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile.Tests.Layout;

// Tier 0 — 에뮬레이터 없이 기기별 레이아웃 계산값을 잠그는 사전 게이트.
//
// 이 테스트는 Android PNG를 대체하지 않는다. Android Skia 텍스트 렌더링, 그림자,
// 안티앨리어싱, 실제 status/navigation inset은 Tier 1/2 캡처로만 확인한다.
// 목적은 XAML/dp 변경 뒤 전 기기의 scale/gap/font/stroke 계열 값이 의도 없이
// 드리프트했는지 수초 안에 잡는 것이다.
public sealed class LayoutSpecSnapshotTests
{
    private const double PortraitSystemBarsDp = S22UltraBaseline.PortraitHeightDp - S22UltraBaseline.PortraitViewportHeightDp;
    private const double LandscapeSystemBarsDp = S22UltraBaseline.LandscapeHeightDp - S22UltraBaseline.LandscapeViewportHeightDp;

    [Fact]
    public void LayoutSpecSnapshotMatchesCurrentCalculatorSizing()
    {
        var snapshotPath = FindRepoFile("tests/ScientificCalculator.Mobile.Tests/Layout/LayoutSpecSnapshot.json");
        var current = BuildSnapshot();
        var currentJson = Serialize(current);

        if (!File.Exists(snapshotPath) || ShouldUpdateBaseline())
        {
            Directory.CreateDirectory(Path.GetDirectoryName(snapshotPath)!);
            File.WriteAllText(snapshotPath, currentJson, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            Assert.True(File.Exists(snapshotPath), $"LayoutSpecSnapshot.json 생성 실패: {snapshotPath}");
            return;
        }

        var committedJson = File.ReadAllText(snapshotPath);
        if (!string.Equals(NormalizeNewlines(committedJson), NormalizeNewlines(currentJson), StringComparison.Ordinal))
        {
            Assert.Fail(
                "Tier 0 LayoutSpec 계산값이 committed LayoutSpecSnapshot.json과 다르다. " +
                "의도된 레이아웃 정책 변경이면 UPDATE_BASELINE_SNAPSHOT=1로 스냅샷을 갱신한다. " +
                $"경로: {snapshotPath}\n{BuildDiffMessage(committedJson, currentJson)}");
        }
    }

    [Fact]
    public void S22CurrentLayoutSpecStaysProtected()
    {
        var snapshot = BuildSnapshot();
        var s22 = snapshot.Devices.Single(device => device.Slug == "galaxy_s22_ultra_user");
        var portrait = s22.States.Single(state => state.State == "portraitBasic");
        var landscape = s22.States.Single(state => state.State == "landscapeBasic");

        Assert.False(portrait.UnsupportedByPolicy);
        Assert.False(landscape.UnsupportedByPolicy);
        Assert.Equal(1.0, portrait.ScaleX!.Value, 6);
        Assert.Equal(1.0, portrait.ScaleY!.Value, 6);
        Assert.Equal(1.0, portrait.ScaleUniform!.Value, 6);
        Assert.Equal(1.0, landscape.ScaleX!.Value, 6);
        Assert.Equal(1.0, landscape.ScaleY!.Value, 6);
        Assert.Equal(1.0, landscape.ScaleUniform!.Value, 6);

        Assert.Equal(S22UltraSizing.PortraitDisplayHeightDp, portrait.PortraitDisplayHeight!.Value, 6);
        Assert.Equal(S22UltraSizing.PortraitKeypadColumnGapDp, portrait.KeypadColumnGap!.Value, 6);
        Assert.Equal(S22UltraSizing.PortraitKeypadRowGapDp, portrait.KeypadRowGap!.Value, 6);
        Assert.Equal(S22UltraSizing.PortraitLcdResultTranslationYDp, portrait.LcdResultTranslationY!.Value, 6);
        Assert.Equal(S22UltraSizing.LandscapeDisplayHeightDp, landscape.LandscapeDisplayHeight!.Value, 6);
        Assert.Equal(S22UltraSizing.LandscapeKeypadColumnGapDp, landscape.KeypadColumnGap!.Value, 6);
        Assert.Equal(S22UltraSizing.LandscapeKeypadRowGapDp, landscape.KeypadRowGap!.Value, 6);
        Assert.Equal(S22UltraSizing.LandscapeLcdResultTranslationYDp, landscape.LcdResultTranslationY!.Value, 6);
    }

    private static LayoutSpecSnapshot BuildSnapshot()
    {
        var manifest = LoadDeviceManifest();
        var devices = manifest
            .Select(device => new DeviceLayoutSpec(
                Slug: device.Slug,
                Label: device.Label,
                WidthDp: Round(device.WidthDp),
                HeightDp: Round(device.HeightDp),
                Density: device.Density,
                States: BuildStates(device).ToArray()))
            .OrderBy(device => device.Slug, StringComparer.Ordinal)
            .ToArray();

        return new LayoutSpecSnapshot(
            Schema: 1,
            Purpose: "Tier 0 layout spec only. Android PNG pixel evidence still requires Tier 1/2 capture.",
            ViewportModel: "manifest full dp minus S22 baseline system-bar dp: portrait 71dp, landscape 23dp",
            Devices: devices);
    }

    private static IEnumerable<StateLayoutSpec> BuildStates(DeviceProfile device)
    {
        yield return BuildState(device, "portraitBasic", landscape: false, scientific: false);
        yield return BuildState(device, "portraitSci", landscape: false, scientific: true);
        yield return BuildState(device, "landscapeBasic", landscape: true, scientific: false);
        yield return BuildState(device, "landscapeSci", landscape: true, scientific: true);
    }

    private static StateLayoutSpec BuildState(DeviceProfile device, string state, bool landscape, bool scientific)
    {
        if (IsUnsupported(device.Slug, landscape))
        {
            return StateLayoutSpec.Unsupported(state);
        }

        var fullWidth = landscape ? device.HeightDp : device.WidthDp;
        var fullHeight = landscape ? device.WidthDp : device.HeightDp;
        if (device.Slug == "galaxy_s22_ultra_user")
        {
            fullWidth = landscape ? S22UltraBaseline.LandscapeWidthDp : S22UltraBaseline.PortraitWidthDp;
            fullHeight = landscape ? S22UltraBaseline.LandscapeHeightDp : S22UltraBaseline.PortraitHeightDp;
        }

        var viewportHeight = Math.Max(1.0, fullHeight - (landscape ? LandscapeSystemBarsDp : PortraitSystemBarsDp));
        var viewModel = CreateViewModel();
        viewModel.SetViewportSize(fullWidth, viewportHeight);
        if (scientific)
        {
            viewModel.ToggleScientificCommand.Execute(null);
        }

        if (!viewModel.IsLandscape)
        {
            viewModel.PortraitButtonRowHeight = EstimatePortraitButtonRowHeight(viewModel, viewportHeight, scientific);
        }

        var keyColumnGap = viewModel.IsLandscape ? viewModel.LandscapeKeypadColumnGap : viewModel.PortraitKeypadColumnGap;
        var keyRowGap = viewModel.IsLandscape ? viewModel.LandscapeKeypadRowGap : viewModel.PortraitKeypadRowGap;
        var displayHeight = viewModel.IsLandscape ? viewModel.LandscapeDisplayHeight : viewModel.PortraitDisplayHeight;
        var lcdResultTranslation = (viewModel.IsLandscape
            ? S22UltraSizing.LandscapeLcdResultTranslationYDp
            : S22UltraSizing.PortraitLcdResultTranslationYDp)
            + viewModel.LcdResultVerticalPositionCorrection;

        return new StateLayoutSpec(
            State: state,
            UnsupportedByPolicy: false,
            PolicyReason: null,
            ViewportWidthDp: Round(fullWidth),
            ViewportHeightDp: Round(viewportHeight),
            UsesLandscapeLayout: viewModel.IsLandscape,
            IsLargeScreen: viewModel.IsLargeScreen,
            ScaleX: Round(viewModel.Scale.ScaleX),
            ScaleY: Round(viewModel.Scale.ScaleY),
            ScaleUniform: Round(viewModel.ScaleUniform),
            PortraitDisplayHeight: Round(viewModel.PortraitDisplayHeight),
            LandscapeDisplayHeight: Round(viewModel.LandscapeDisplayHeight),
            PortraitButtonRowHeight: Round(viewModel.PortraitButtonRowHeight),
            KeypadColumnGap: Round(keyColumnGap),
            KeypadRowGap: Round(keyRowGap),
            PortraitAGap: Round(viewModel.PortraitAGap),
            LandscapeAGap: Round(viewModel.LandscapeAGap),
            DisplayHeight: Round(displayHeight),
            LcdContentScale: Round(viewModel.LcdContentScale),
            LcdGlassVerticalCorrection: Round(viewModel.LcdGlassVerticalPositionCorrection),
            LcdResultVerticalCorrection: Round(viewModel.LcdResultVerticalPositionCorrection),
            LcdResultTranslationY: Round(lcdResultTranslation),
            DividerThickness: Round(viewModel.ScaledDividerThickness),
            OuterShellStrokeThickness: Round(viewModel.OuterShellStrokeThickness),
            InnerShellStrokeThickness: Round(viewModel.InnerShellStrokeThickness),
            DisplayFrameStrokeThickness: Round(viewModel.DisplayFrameStrokeThickness),
            DisplayInnerStrokeThickness: Round(viewModel.DisplayInnerStrokeThickness),
            KeyBorderWidth: Round(viewModel.KeyBorderWidth),
            OuterShellCornerRadius: Round(viewModel.OuterShellCornerRadius),
            InnerShellCornerRadius: Round(viewModel.InnerShellCornerRadius),
            DisplayFrameCornerRadius: Round(viewModel.DisplayFrameCornerRadius),
            DisplayGlassCornerRadius: Round(viewModel.DisplayGlassCornerRadius),
            KeyCornerRadius: viewModel.KeyCornerRadius,
            OuterShadowOffsetY: Round(viewModel.OuterShadowOffset.Y),
            OuterShadowRadius: Round(viewModel.OuterShadowRadius),
            DisplayShadowOffsetY: Round(viewModel.DisplayShadowOffset.Y),
            DisplayShadowRadius: Round(viewModel.DisplayShadowRadius),
            KeyShadowOffsetY: Round(viewModel.KeyShadowOffset.Y),
            KeyShadowRadius: Round(viewModel.KeyShadowRadius),
            LcdExpressionFontSize: Round(viewModel.LcdExpressionFontSize),
            LcdStatusFontSize: Round(viewModel.LcdStatusFontSize),
            LcdMiniHistoryFontSize: Round(viewModel.LcdMiniHistoryFontSize),
            LcdToastFontSize: Round(viewModel.LcdToastFontSize),
            KeyNumberFontSize: Round(viewModel.KeyNumberFontSize),
            KeyOperatorFontSize: Round(viewModel.KeyOperatorFontSize),
            KeyActionFontSize: Round(viewModel.KeyActionFontSize),
            PortraitScientificKeyFontSize: Round(viewModel.PortraitScientificKeyFontSize),
            LandscapeKeyNumberFontSize: Round(viewModel.LandscapeKeyNumberFontSize),
            LandscapeKeyFunctionFontSize: Round(viewModel.LandscapeKeyFunctionFontSize),
            LandscapeKeyActionFontSize: Round(viewModel.LandscapeKeyActionFontSize),
            LandscapeKeySmallFunctionFontSize: Round(viewModel.LandscapeKeySmallFunctionFontSize),
            LandscapeScientificKeyFontSize: Round(viewModel.LandscapeScientificKeyFontSize),
            LandscapeEqualFontSize: Round(viewModel.LandscapeEqualFontSize));
    }

    private static bool IsUnsupported(string slug, bool landscape) =>
        slug == "zflip6_cover_square"
        || (landscape && (slug == "zfold7_outer_narrow" || slug == "zfold7_inner_split"));

    private static double EstimatePortraitButtonRowHeight(MainViewModel viewModel, double viewportHeight, bool scientific)
    {
        const int portraitKeypadButtonRows = 7;
        var visibleScientificRows = scientific ? 2 : 0;
        var visibleButtonRows = 1 + visibleScientificRows + portraitKeypadButtonRows;
        var availableHeight = Math.Max(1.0, viewportHeight);
        return Math.Max(
            20.0,
            (availableHeight
                - viewModel.PortraitDisplayHeight
                - viewModel.PortraitKeypadRowGap
                - ((visibleButtonRows - 1) * viewModel.PortraitKeypadRowGap))
            / visibleButtonRows);
    }

    private static MainViewModel CreateViewModel() =>
        new(
            new CalculatorEngineFactory(),
            new FakeHistoryRepository(),
            new DisplayFormatter(),
            new FakeNavigationService(),
            new FakeMainPageDialogs());

    private static DeviceProfile[] LoadDeviceManifest()
    {
        var path = FindRepoFile("scripts/agent-loop/android-device-matrix.json");
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<DeviceProfile[]>(json, JsonOptions())
            ?? throw new InvalidOperationException("android-device-matrix.json 파싱 결과가 비어 있다.");
    }

    private static JsonSerializerOptions JsonOptions() => new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private static string Serialize(LayoutSpecSnapshot snapshot) =>
        JsonSerializer.Serialize(snapshot, JsonOptions()) + Environment.NewLine;

    private static bool ShouldUpdateBaseline()
    {
        var raw = Environment.GetEnvironmentVariable("UPDATE_BASELINE_SNAPSHOT");
        return !string.IsNullOrEmpty(raw)
            && (raw == "1" || raw.Equals("true", StringComparison.OrdinalIgnoreCase));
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

    private static double Round(double value) => Math.Round(value, 6);

    private static string NormalizeNewlines(string value) =>
        value.Replace("\r\n", "\n").Replace("\r", "\n");

    private static string BuildDiffMessage(string committed, string current)
    {
        var committedLines = NormalizeNewlines(committed).Split('\n');
        var currentLines = NormalizeNewlines(current).Split('\n');
        var max = Math.Max(committedLines.Length, currentLines.Length);
        var sb = new StringBuilder();
        var shown = 0;
        for (var i = 0; i < max && shown < 30; i++)
        {
            var before = i < committedLines.Length ? committedLines[i] : "<없음>";
            var after = i < currentLines.Length ? currentLines[i] : "<없음>";
            if (string.Equals(before, after, StringComparison.Ordinal))
            {
                continue;
            }

            sb.AppendLine($"  line {i + 1}");
            sb.AppendLine($"    committed: {before}");
            sb.AppendLine($"    current  : {after}");
            shown++;
        }

        return sb.ToString();
    }

    private sealed record DeviceProfile(
        string Slug,
        string Label,
        int LcdWidth,
        int LcdHeight,
        int Density)
    {
        public double WidthDp => LcdWidth * 160.0 / Density;
        public double HeightDp => LcdHeight * 160.0 / Density;
    }

    private sealed record LayoutSpecSnapshot(
        int Schema,
        string Purpose,
        string ViewportModel,
        DeviceLayoutSpec[] Devices);

    private sealed record DeviceLayoutSpec(
        string Slug,
        string Label,
        double WidthDp,
        double HeightDp,
        int Density,
        StateLayoutSpec[] States);

    private sealed record StateLayoutSpec(
        string State,
        bool UnsupportedByPolicy,
        string? PolicyReason,
        double? ViewportWidthDp,
        double? ViewportHeightDp,
        bool? UsesLandscapeLayout,
        bool? IsLargeScreen,
        double? ScaleX,
        double? ScaleY,
        double? ScaleUniform,
        double? PortraitDisplayHeight,
        double? LandscapeDisplayHeight,
        double? PortraitButtonRowHeight,
        double? KeypadColumnGap,
        double? KeypadRowGap,
        double? PortraitAGap,
        double? LandscapeAGap,
        double? DisplayHeight,
        double? LcdContentScale,
        double? LcdGlassVerticalCorrection,
        double? LcdResultVerticalCorrection,
        double? LcdResultTranslationY,
        double? DividerThickness,
        double? OuterShellStrokeThickness,
        double? InnerShellStrokeThickness,
        double? DisplayFrameStrokeThickness,
        double? DisplayInnerStrokeThickness,
        double? KeyBorderWidth,
        double? OuterShellCornerRadius,
        double? InnerShellCornerRadius,
        double? DisplayFrameCornerRadius,
        double? DisplayGlassCornerRadius,
        int? KeyCornerRadius,
        double? OuterShadowOffsetY,
        double? OuterShadowRadius,
        double? DisplayShadowOffsetY,
        double? DisplayShadowRadius,
        double? KeyShadowOffsetY,
        double? KeyShadowRadius,
        double? LcdExpressionFontSize,
        double? LcdStatusFontSize,
        double? LcdMiniHistoryFontSize,
        double? LcdToastFontSize,
        double? KeyNumberFontSize,
        double? KeyOperatorFontSize,
        double? KeyActionFontSize,
        double? PortraitScientificKeyFontSize,
        double? LandscapeKeyNumberFontSize,
        double? LandscapeKeyFunctionFontSize,
        double? LandscapeKeyActionFontSize,
        double? LandscapeKeySmallFunctionFontSize,
        double? LandscapeScientificKeyFontSize,
        double? LandscapeEqualFontSize)
    {
        public static StateLayoutSpec Unsupported(string state) =>
            new(
                State: state,
                UnsupportedByPolicy: true,
                PolicyReason: "unsupported_by_policy",
                ViewportWidthDp: null,
                ViewportHeightDp: null,
                UsesLandscapeLayout: null,
                IsLargeScreen: null,
                ScaleX: null,
                ScaleY: null,
                ScaleUniform: null,
                PortraitDisplayHeight: null,
                LandscapeDisplayHeight: null,
                PortraitButtonRowHeight: null,
                KeypadColumnGap: null,
                KeypadRowGap: null,
                PortraitAGap: null,
                LandscapeAGap: null,
                DisplayHeight: null,
                LcdContentScale: null,
                LcdGlassVerticalCorrection: null,
                LcdResultVerticalCorrection: null,
                LcdResultTranslationY: null,
                DividerThickness: null,
                OuterShellStrokeThickness: null,
                InnerShellStrokeThickness: null,
                DisplayFrameStrokeThickness: null,
                DisplayInnerStrokeThickness: null,
                KeyBorderWidth: null,
                OuterShellCornerRadius: null,
                InnerShellCornerRadius: null,
                DisplayFrameCornerRadius: null,
                DisplayGlassCornerRadius: null,
                KeyCornerRadius: null,
                OuterShadowOffsetY: null,
                OuterShadowRadius: null,
                DisplayShadowOffsetY: null,
                DisplayShadowRadius: null,
                KeyShadowOffsetY: null,
                KeyShadowRadius: null,
                LcdExpressionFontSize: null,
                LcdStatusFontSize: null,
                LcdMiniHistoryFontSize: null,
                LcdToastFontSize: null,
                KeyNumberFontSize: null,
                KeyOperatorFontSize: null,
                KeyActionFontSize: null,
                PortraitScientificKeyFontSize: null,
                LandscapeKeyNumberFontSize: null,
                LandscapeKeyFunctionFontSize: null,
                LandscapeKeyActionFontSize: null,
                LandscapeKeySmallFunctionFontSize: null,
                LandscapeScientificKeyFontSize: null,
                LandscapeEqualFontSize: null);
    }

    private sealed class FakeHistoryRepository : IHistoryRepository
    {
        public Task<IReadOnlyList<StandardHistoryEntry>> LoadAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<StandardHistoryEntry>>([]);

        public Task SaveAsync(IEnumerable<StandardHistoryEntry> nextEntries, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task ClearAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class FakeNavigationService : INavigationService
    {
        public Task GoToAsync(string route) => Task.CompletedTask;
    }

    private sealed class FakeMainPageDialogs : IMainPageDialogs
    {
        public Task<bool> ConfirmClearHistoryAsync() => Task.FromResult(false);

        public Task<string?> EditCurrentMemoAsync(string message, string initialValue) => Task.FromResult<string?>(null);

        public Task<string?> EditHistoryNoteAsync(StandardHistoryEntry entry) => Task.FromResult<string?>(null);

        public Task<string?> PickToolAsync() => Task.FromResult<string?>(null);
    }
}

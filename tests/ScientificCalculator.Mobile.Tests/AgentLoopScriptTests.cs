using Xunit;

namespace ScientificCalculator.Mobile.Tests;

public sealed class AgentLoopScriptTests
{
    [Fact]
    public void DeployAndCaptureDisablesIncrementalInstall()
    {
        var scriptPath = FindRepoFile("scripts/agent-loop/Deploy-AndCapture.ps1");
        var script = File.ReadAllText(scriptPath);

        Assert.Contains("install --no-incremental -r $apk", script, StringComparison.Ordinal);
    }

    [Fact]
    public void DebugEmulatorRunDefaultsToEmbeddedDeployMode()
    {
        var scriptPath = FindRepoFile("scripts/agent-loop/Deploy-AndCapture.ps1");
        var script = File.ReadAllText(scriptPath);

        Assert.Contains("[ValidateSet('Embedded','FastDeployment')]", script, StringComparison.Ordinal);
        Assert.Contains("[string]$DebugDeployMode = 'Embedded'", script, StringComparison.Ordinal);
        Assert.Contains("RuntimeIdentifier=android-x64", script, StringComparison.Ordinal);
        Assert.Contains("ApkDebugX64", script, StringComparison.Ordinal);
        Assert.Contains("-p:EmbedAssembliesIntoApk=true", script, StringComparison.Ordinal);
        Assert.Contains("Get-EffectiveDeployMode", script, StringComparison.Ordinal);
    }

    [Fact]
    public void DebugGalaxyBuildEmbedsAssembliesIntoArm64Apk()
    {
        var scriptPath = FindRepoFile("scripts/agent-loop/Deploy-AndCapture.ps1");
        var script = File.ReadAllText(scriptPath);

        Assert.Contains("$kind -eq 'galaxy' -and $cfg -eq 'Debug'", script, StringComparison.Ordinal);
        Assert.Contains("-p:RuntimeIdentifier=android-arm64", script, StringComparison.Ordinal);
        Assert.Contains("-p:EmbedAssembliesIntoApk=true", script, StringComparison.Ordinal);
        Assert.Contains("-p:AndroidPackageFormat=apk", script, StringComparison.Ordinal);
    }

    [Fact]
    public void FastDeploymentIsLimitedToDebugEmulatorRunAndCanFallback()
    {
        var scriptPath = FindRepoFile("scripts/agent-loop/Deploy-AndCapture.ps1");
        var script = File.ReadAllText(scriptPath);

        Assert.Contains("FastDeployment is only supported for -Action run -Target emulator with Debug configuration.", script, StringComparison.Ordinal);
        Assert.Contains("Invoke-FastDeploymentSync", script, StringComparison.Ordinal);
        Assert.Contains("Invoke-EmbeddedFallbackRun", script, StringComparison.Ordinal);
        Assert.Contains("files/.__override__/$assetAbi", script, StringComparison.Ordinal);
        Assert.Contains("No assemblies found", script, StringComparison.Ordinal);
        Assert.Contains(".__override__", script, StringComparison.Ordinal);
        Assert.Contains("Input dispatching timed out", script, StringComparison.Ordinal);
    }

    [Fact]
    public void LastRunRecordsDeployModeFallbackAndAndroidLaunchTimes()
    {
        var scriptPath = FindRepoFile("scripts/agent-loop/Deploy-AndCapture.ps1");
        var script = File.ReadAllText(scriptPath);

        Assert.Contains("deployMode", script, StringComparison.Ordinal);
        Assert.Contains("fallbackUsed", script, StringComparison.Ordinal);
        Assert.Contains("fallbackReason", script, StringComparison.Ordinal);
        Assert.Contains("androidTotalTimeMs", script, StringComparison.Ordinal);
        Assert.Contains("androidWaitTimeMs", script, StringComparison.Ordinal);
        Assert.Contains("syncSeconds", script, StringComparison.Ordinal);
        Assert.Contains("fastDeployCacheHit", script, StringComparison.Ordinal);
        Assert.Contains("installSkipped", script, StringComparison.Ordinal);
    }

    [Fact]
    public void FastDeploymentSyncSkipsWhenAssetManifestAlreadyMatchesDevice()
    {
        var scriptPath = FindRepoFile("scripts/agent-loop/Deploy-AndCapture.ps1");
        var script = File.ReadAllText(scriptPath);

        Assert.Contains("New-FastDeploymentManifestHash", script, StringComparison.Ordinal);
        Assert.Contains(".agent-loop-fastdeploy.sha256", script, StringComparison.Ordinal);
        Assert.Contains("FastDeployment assets already current; skipping push.", script, StringComparison.Ordinal);
        Assert.Contains("Get-RemoteFastDeploymentManifestHash", script, StringComparison.Ordinal);
        Assert.Contains("Set-RemoteFastDeploymentManifestHash", script, StringComparison.Ordinal);
        Assert.Contains("$script:LastFastDeployCacheHit = $true", script, StringComparison.Ordinal);
        Assert.Contains("$script:LastFastDeployCacheHit = $false", script, StringComparison.Ordinal);
    }

    [Fact]
    public void FastDeploymentRunSkipsInstallWhenApkHashAlreadyMatchesDevice()
    {
        var scriptPath = FindRepoFile("scripts/agent-loop/Deploy-AndCapture.ps1");
        var script = File.ReadAllText(scriptPath);

        Assert.Contains(".agent-loop-apk.sha256", script, StringComparison.Ordinal);
        Assert.Contains("Get-RemoteFastDeploymentApkHash", script, StringComparison.Ordinal);
        Assert.Contains("Set-RemoteFastDeploymentApkHash", script, StringComparison.Ordinal);
        Assert.Contains("Test-FastDeploymentInstallCurrent", script, StringComparison.Ordinal);
        Assert.Contains("FastDeployment APK already installed; skipping install.", script, StringComparison.Ordinal);
        Assert.Contains("$row.installSkipped = $true", script, StringComparison.Ordinal);
    }

    [Fact]
    public void ProjectAgentInstructionsPreferFastDeploymentForDevelopmentChecks()
    {
        var agents = File.ReadAllText(FindRepoFile("AGENTS.md"));
        var claude = File.ReadAllText(FindRepoFile("CLAUDE.md"));
        var docs = File.ReadAllText(FindRepoFile("docs/agents/emulator-loop.md"));

        foreach (var text in new[] { agents, claude, docs })
        {
            Assert.Contains("Deploy-AndCapture.ps1 -Action run -Target emulator -DebugDeployMode FastDeployment", text, StringComparison.Ordinal);
            Assert.Contains("fallback", text, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("syncSeconds", text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void ProjectIncludesMatchingFastLoopSkillsForCodexAndClaude()
    {
        var codexSkill = File.ReadAllText(FindRepoFile(".codex/skills/android-emulator-fast-loop/SKILL.md"));
        var claudeSkill = File.ReadAllText(FindRepoFile(".claude/skills/android-emulator-fast-loop/SKILL.md"));

        Assert.Equal(codexSkill, claudeSkill);
        Assert.Contains("name: android-emulator-fast-loop", codexSkill, StringComparison.Ordinal);
        Assert.Contains("Deploy-AndCapture.ps1 -Action run -Target emulator -DebugDeployMode FastDeployment", codexSkill, StringComparison.Ordinal);
        Assert.Contains("Never use FastDeployment for Galaxy, explicit Release, store, phone-install, or compatibility verification.", codexSkill, StringComparison.Ordinal);
        Assert.Contains("build/install/sync/launch", codexSkill, StringComparison.Ordinal);
    }

    [Fact]
    public void SmokeTestForcesPortraitBeforeCoordinateSensitiveSteps()
    {
        var script = File.ReadAllText(FindRepoFile("scripts/agent-loop/Smoke-Test.ps1"));

        Assert.Contains("Set-DevicePortrait", script, StringComparison.Ordinal);
        Assert.Contains("Smoke 1/7: cold launch via Deploy-AndCapture run", script, StringComparison.Ordinal);
        Assert.Contains("Smoke 2/7: type 1024*768 then =", script, StringComparison.Ordinal);
        Assert.True(
            script.IndexOf("Set-DevicePortrait", StringComparison.Ordinal) <
            script.IndexOf("Smoke 2/7: type 1024*768 then =", StringComparison.Ordinal));
    }

    [Fact]
    public void SmokeTestWritesKoreanReportAndUsesAutomationIdsForMainKeys()
    {
        var script = File.ReadAllText(FindRepoFile("scripts/agent-loop/Smoke-Test.ps1"));

        Assert.Contains("# Smoke 테스트 리포트", script, StringComparison.Ordinal);
        Assert.Contains("**판정:**", script, StringComparison.Ordinal);
        Assert.Contains("AutomationId 확인", script, StringComparison.Ordinal);
        Assert.Contains("7단계 골든패스 완료", script, StringComparison.Ordinal);
        Assert.Contains("Find-BoundsByResourceSuffix", script, StringComparison.Ordinal);
        Assert.Contains("TapByResourceSuffix 'Toolbar_Sci'", script, StringComparison.Ordinal);
        Assert.Contains("TapByResourceSuffix 'Key_MAdd'", script, StringComparison.Ordinal);
        Assert.Contains("TapByResourceSuffix 'History_Close'", script, StringComparison.Ordinal);
        Assert.Contains("TapByResourceSuffix 'Settings_ProgrammerButton'", script, StringComparison.Ordinal);
        Assert.DoesNotContain("# Smoke Test Report", script, StringComparison.Ordinal);
    }

    [Fact]
    public void MatrixCaptureSeparatesUnsupportedPolicyFromFailures()
    {
        var captureScript = File.ReadAllText(FindRepoFile("scripts/agent-loop/Capture-AndroidDeviceMatrix.ps1"));
        var analysisScript = File.ReadAllText(FindRepoFile("scripts/agent-loop/Analyze-AndroidDeviceMatrix.ps1"));

        Assert.Contains("Get-DeviceSupportPolicy", captureScript, StringComparison.Ordinal);
        Assert.Contains("zflip6_cover_square", captureScript, StringComparison.Ordinal);
        Assert.Contains("zfold7_outer_narrow", captureScript, StringComparison.Ordinal);
        Assert.Contains("zfold7_inner_split", captureScript, StringComparison.Ordinal);
        Assert.Contains("foreach ($capture in @('landscapeBasic', 'landscapeSci'))", captureScript, StringComparison.Ordinal);
        Assert.Contains("Z Fold landscape captures are intentionally skipped; portrait calculator-only is the supported target.", captureScript, StringComparison.Ordinal);
        Assert.Contains("unsupported_by_policy", captureScript, StringComparison.Ordinal);
        Assert.Contains("unsupportedCaptures", captureScript, StringComparison.Ordinal);
        Assert.Contains("[switch]$IncludeBaseline", captureScript, StringComparison.Ordinal);
        Assert.Contains("galaxy_s22_ultra_user AVD is still captured as current-code comparison evidence", captureScript, StringComparison.Ordinal);
        Assert.Contains("never overwrites the protected baseline folder", captureScript, StringComparison.Ordinal);
        Assert.DoesNotContain("Where-Object { $_.slug -ne $BaselineSlug }", captureScript, StringComparison.Ordinal);

        Assert.Contains("UNSUPPORTED", analysisScript, StringComparison.Ordinal);
        Assert.Contains("unsupportedCaptures", analysisScript, StringComparison.Ordinal);
        Assert.Contains("unsupported_by_policy", analysisScript, StringComparison.Ordinal);
        Assert.Contains("if ($rid -like \"*$key*\")", analysisScript, StringComparison.Ordinal);
        Assert.Contains("Get-Content $uidumpPath -Raw -Encoding UTF8", analysisScript, StringComparison.Ordinal);
        Assert.Contains("Get-Content $dumpPath -Raw -Encoding UTF8", captureScript, StringComparison.Ordinal);
        Assert.Contains("minHeightDp -lt 20", analysisScript, StringComparison.Ordinal);
        Assert.Contains("레이아웃 붕괴", analysisScript, StringComparison.Ordinal);
        Assert.Contains("if ($key -eq 'lcdInkHeightRatio')", analysisScript, StringComparison.Ordinal);
        Assert.Contains("ratio FAIL/WARN 게이트에 올리지 않는다", analysisScript, StringComparison.Ordinal);
        Assert.Contains("} elseif ($positionErrorPx -le 4.0) {", analysisScript, StringComparison.Ordinal);
        Assert.Contains("[double]$GapAbsToleranceDp = 1.0", analysisScript, StringComparison.Ordinal);
        Assert.Contains("mdpi 정수-px 반올림(최대 약 1dp)", analysisScript, StringComparison.Ordinal);
        Assert.Contains("LCD 결과 숫자 보조 게이트가 WARN입니다: ${minPadDp}dp", analysisScript, StringComparison.Ordinal);
        Assert.Contains("결과 숫자 크기 보조값이 기준 범위를 넘었습니다", analysisScript, StringComparison.Ordinal);
        Assert.DoesNotContain("$verdicts.Add('FAIL')\r\n        $issues.Add(\"결과 숫자 크기 보조값", analysisScript, StringComparison.Ordinal);
    }

    [Fact]
    public void MatrixCaptureDefaultsToCommaStressDisplayAndGeneratesBaselineScalePairs()
    {
        var captureScript = File.ReadAllText(FindRepoFile("scripts/agent-loop/Capture-AndroidDeviceMatrix.ps1"));
        var analysisScript = File.ReadAllText(FindRepoFile("scripts/agent-loop/Analyze-AndroidDeviceMatrix.ps1"));

        Assert.Contains("[string]$SeedDisplayValue = '1234567890'", captureScript, StringComparison.Ordinal);
        Assert.Contains("[switch]$FastMatrix", captureScript, StringComparison.Ordinal);
        Assert.Contains("matrixMode  = if ($FastMatrix) { 'FastMatrix' } else { 'ColdMatrix' }", captureScript, StringComparison.Ordinal);
        Assert.Contains("apkHash", captureScript, StringComparison.Ordinal);
        Assert.Contains("installSkipped = $false", captureScript, StringComparison.Ordinal);
        Assert.Contains("Find-RunningAvdSerial", captureScript, StringComparison.Ordinal);
        Assert.Contains("fast_matrix_multi_slug_keepalive_disabled", captureScript, StringComparison.Ordinal);
        Assert.Contains("FastMatrix: keeping emulator alive for next same-slug run", captureScript, StringComparison.Ordinal);
        Assert.Contains("Format-SeedDisplayValue", captureScript, StringComparison.Ordinal);
        Assert.Contains("Set-SeedDisplayValue", captureScript, StringComparison.Ordinal);
        Assert.Contains("Get-ClickableCentersByResourceSuffix", captureScript, StringComparison.Ordinal);
        Assert.Contains("Key_Clear_Landscape", captureScript, StringComparison.Ordinal);
        Assert.Contains("${key}_Landscape", captureScript, StringComparison.Ordinal);
        Assert.Contains("$targetDigits = ($seedValue -replace '[^\\d]', '')", captureScript, StringComparison.Ordinal);
        Assert.Contains("seedDisplayFormatted", captureScript, StringComparison.Ordinal);
        Assert.Contains("LCD 결과에 `1,234,567,890`", captureScript, StringComparison.Ordinal);
        Assert.Contains("Start-TimingStage", captureScript, StringComparison.Ordinal);
        Assert.Contains("surfaceFlingerReady", captureScript, StringComparison.Ordinal);
        Assert.Contains("capture_", captureScript, StringComparison.Ordinal);
        Assert.Contains("Invoke-ProcessLinesWithTimeout", captureScript, StringComparison.Ordinal);
        Assert.Contains("Invoke-AdbLinesWithTimeout", captureScript, StringComparison.Ordinal);
        Assert.Contains("Get-AdbDeviceRows", captureScript, StringComparison.Ordinal);
        Assert.Contains("Get-MatrixOwnedEmulatorProcesses", captureScript, StringComparison.Ordinal);
        Assert.Contains("Stop-MatrixOwnedEmulatorProcesses", captureScript, StringComparison.Ordinal);
        Assert.Contains("bootHeartbeats", captureScript, StringComparison.Ordinal);
        Assert.Contains("bootRecoveryActions", captureScript, StringComparison.Ordinal);
        Assert.Contains("adb_devices_timeout", captureScript, StringComparison.Ordinal);
        Assert.Contains("offline_transport_seen", captureScript, StringComparison.Ordinal);
        Assert.Contains("raw_process_cleanup_before_boot", captureScript, StringComparison.Ordinal);
        Assert.Contains("'emu', 'avd', 'name'", captureScript, StringComparison.Ordinal);
        Assert.Contains("timing_sla_failed", captureScript, StringComparison.Ordinal);
        Assert.Contains("30분 초과 모델", captureScript, StringComparison.Ordinal);

        Assert.Contains("Extract-CalcUpscalePair.ps1", analysisScript, StringComparison.Ordinal);
        Assert.Contains("baseline-scale PNG 생성", analysisScript, StringComparison.Ordinal);
        Assert.Contains("baseline-scale PNG 자동 생성 시작", analysisScript, StringComparison.Ordinal);
        Assert.Contains("-BaselineRatiosPath", captureScript, StringComparison.Ordinal);
    }

    [Fact]
    public void MatrixCaptureNeverMarksCalculatorEvidenceAsCanvas()
    {
        var captureScript = File.ReadAllText(FindRepoFile("scripts/agent-loop/Capture-AndroidDeviceMatrix.ps1"));

        Assert.Contains("$normalizeCaptureName $hit \"$slugKebab-basic\" 'portrait'", captureScript, StringComparison.Ordinal);
        Assert.Contains("$normalizeCaptureName $hit \"$slugKebab-sci\" 'portrait'", captureScript, StringComparison.Ordinal);
        Assert.Contains("$normalizeCaptureName $hit \"$slugKebab-basic\" 'landscape'", captureScript, StringComparison.Ordinal);
        Assert.Contains("$normalizeCaptureName $hit \"$slugKebab-sci\" 'landscape'", captureScript, StringComparison.Ordinal);
        Assert.DoesNotContain("-canvas", captureScript, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void S22FastCaptureUsesSingleSlugFastMatrixWarmLoop()
    {
        var script = File.ReadAllText(FindRepoFile("scripts/agent-loop/Capture-S22Fast.ps1"));

        Assert.Contains("'galaxy_s22_ultra_user'", script, StringComparison.Ordinal);
        Assert.Contains("'-FastMatrix'", script, StringComparison.Ordinal);
        Assert.Contains("development warm evidence", script, StringComparison.Ordinal);
        Assert.Contains("keep it alive after success", script, StringComparison.Ordinal);
    }

    [Fact]
    public void ProjectRulesProtectS22BaselineButRequireCurrentComparisonCaptures()
    {
        var agents = File.ReadAllText(FindRepoFile("AGENTS.md"));
        var claude = File.ReadAllText(FindRepoFile("CLAUDE.md"));
        var docs = File.ReadAllText(FindRepoFile("docs/agents/emulator-loop.md"));
        var codexFastLoop = File.ReadAllText(FindRepoFile(".codex/skills/android-emulator-fast-loop/SKILL.md"));
        var claudeFastLoop = File.ReadAllText(FindRepoFile(".claude/skills/android-emulator-fast-loop/SKILL.md"));
        var codexVisualQa = File.ReadAllText(FindRepoFile(".codex/skills/android-ui-visual-qa/SKILL.md"));
        var claudeVisualQa = File.ReadAllText(FindRepoFile(".claude/skills/android-ui-visual-qa/SKILL.md"));

        foreach (var text in new[] { agents, claude, docs })
        {
            Assert.Contains("galaxy_s22_ultra_user", text, StringComparison.Ordinal);
        }

        Assert.Contains("S22 Ultra **현재 코드 비교 캡처**를 포함", agents, StringComparison.Ordinal);
        Assert.Contains("S22 Ultra **현재 코드 비교 캡처**를 포함", claude, StringComparison.Ordinal);
        Assert.Contains("baseline 증거 산출물은 기본 읽기 전용", agents, StringComparison.Ordinal);
        Assert.Contains("baseline 증거 산출물은 기본 읽기 전용", claude, StringComparison.Ordinal);
        Assert.Contains("S22 Ultra 현재 코드 비교 캡처를 포함", docs, StringComparison.Ordinal);
        Assert.Contains("baseline 원본은 덮어쓰지 않음", docs, StringComparison.Ordinal);
        Assert.Contains("current-code comparison capture", codexFastLoop, StringComparison.Ordinal);
        Assert.Contains("current-code comparison capture", claudeFastLoop, StringComparison.Ordinal);
        Assert.Contains("S22 current-code comparison captures", codexVisualQa, StringComparison.Ordinal);
        Assert.Contains("S22 current-code comparison captures", claudeVisualQa, StringComparison.Ordinal);
        Assert.Contains("calculator/LCD/button round shape", codexVisualQa, StringComparison.Ordinal);
        Assert.Contains("calculator/LCD/button round shape", claudeVisualQa, StringComparison.Ordinal);
        Assert.Contains("must not stretch with `scaleX` or `scaleY`", codexVisualQa, StringComparison.Ordinal);
        Assert.Contains("must not stretch with `scaleX` or `scaleY`", claudeVisualQa, StringComparison.Ordinal);
        Assert.Contains("corner radius must remain isotropic, not elliptical", codexVisualQa, StringComparison.Ordinal);
        Assert.Contains("corner radius must remain isotropic, not elliptical", claudeVisualQa, StringComparison.Ordinal);
        Assert.Contains("every non-`=` button within the same capture must have the same vertical height", codexVisualQa, StringComparison.Ordinal);
        Assert.Contains("every non-`=` button within the same capture must have the same vertical height", claudeVisualQa, StringComparison.Ordinal);
    }

    [Fact]
    public void MobileProjectKeepsSentryOutOfDefaultBuilds()
    {
        var projectPath = FindRepoFile("src/ScientificCalculator.Mobile/ScientificCalculator.Mobile.csproj");
        var project = File.ReadAllText(projectPath);

        Assert.Contains("RetroSciCalcEnableSentry", project, StringComparison.Ordinal);
        Assert.Contains("PackageReference Include=\"Sentry.Maui\"", project, StringComparison.Ordinal);
        Assert.Contains("Condition=\"'$(RetroSciCalcEnableSentry)' == 'true'\"", project, StringComparison.Ordinal);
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

        throw new FileNotFoundException($"Could not find {relativePath} from {AppContext.BaseDirectory}.");
    }
}

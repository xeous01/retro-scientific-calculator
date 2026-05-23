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

param(
    [string]$Project = "src/ScientificCalculator.Mobile/ScientificCalculator.Mobile.csproj"
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$projectPath = Join-Path $root $Project

dotnet publish $projectPath `
    -f net9.0-android `
    -c Release `
    --nologo `
    -p:RetroSciCalcEdition=Pro `
    -p:RuntimeIdentifier=android-arm64 `
    -p:AndroidPackageFormat=apk `
    -p:UseSharedCompilation=false `
    /nr:false

if ($LASTEXITCODE -ne 0) {
    throw "Pro Release publish failed with exit code $LASTEXITCODE"
}

$apk = Join-Path $root "src/ScientificCalculator.Mobile/bin/Release/net9.0-android/android-arm64/com.silverbell.retroscicalc.pro-Signed.apk"
if (!(Test-Path $apk)) {
    throw "Pro APK was not produced: $apk"
}

Get-Item $apk | Select-Object FullName, Length, LastWriteTime

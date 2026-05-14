# Release Artifacts — 2026-05-14

Build command:

```powershell
dotnet publish src\ScientificCalculator.Mobile\ScientificCalculator.Mobile.csproj `
  -f net9.0-android -c Release -p:AndroidPackageFormat=aab
dotnet publish src\ScientificCalculator.Mobile\ScientificCalculator.Mobile.csproj `
  -f net9.0-android -c Release -p:AndroidPackageFormat=apk -p:RuntimeIdentifier=android-arm64
```

## App bundle (.aab) — for Play Console

| Field | Value |
|---|---|
| Path | `src/ScientificCalculator.Mobile/bin/Release/net9.0-android/com.seongji.retroscicalc-Signed.aab` |
| Size | **27.31 MiB** (28,638,961 bytes) |
| Package name | `com.seongji.retroscicalc` |
| versionCode | `1` |
| versionName | `1.0.0` |
| min SDK | `21` (Android 5.0) |
| target SDK | `35` (Android 15) |
| compile SDK | `35` |
| Signed | yes (Xamarin debug keystore — replace with upload keystore before Play upload) |

## ARM64 APK — for Galaxy sideload

| Field | Value |
|---|---|
| Path | `src/ScientificCalculator.Mobile/bin/Release/net9.0-android/android-arm64/com.seongji.retroscicalc-Signed.apk` |
| Size | **17.80 MiB** (18,661,836 bytes) |
| Package name | `com.seongji.retroscicalc` |
| versionCode | `1` |
| versionName | `1.0.0` |
| min SDK | `21` |
| target SDK | `35` |
| native ABI | **arm64-v8a** only |
| Locales | 86 packaged locales including `ko` |
| Signed | yes |

## Universal APK (multi-ABI, dev test)

| Field | Value |
|---|---|
| Path | `src/ScientificCalculator.Mobile/bin/Release/net9.0-android/com.seongji.retroscicalc-Signed.apk` |
| Size | **27.31 MiB** |
| native ABI | `arm64-v8a`, `x86_64` (emulator-friendly) |

Use the ARM64-only APK for installing on real Galaxy phones; the multi-ABI APK
is convenient for the x86_64 emulator session described in
`emulator-verification.md`.

## Verification

```powershell
$aapt = "$env:LOCALAPPDATA\Android\Sdk\build-tools\36.0.0\aapt.exe"
& $aapt dump badging "src\ScientificCalculator.Mobile\bin\Release\net9.0-android\android-arm64\com.seongji.retroscicalc-Signed.apk" |
  Select-String "^package|sdkVersion|targetSdkVersion|native-code"
```

Expected output (ARM64 APK):

```
package: name='com.seongji.retroscicalc' versionCode='1' versionName='1.0.0' ...
sdkVersion:'21'
targetSdkVersion:'35'
native-code: 'arm64-v8a'
```

## Outstanding store-readiness items (out of scope for the engineering A+ plan)

- Replace Xamarin debug keystore with the long-lived Play Console upload keystore.
- Localize `application-label` per language (currently English in every locale).
- Verify AAB through `bundletool build-apks` before Play Console submission.
- Privacy policy URL, Data Safety form, content rating, store listing assets.

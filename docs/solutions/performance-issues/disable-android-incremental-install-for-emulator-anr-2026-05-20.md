---
module: agent-loop
date: 2026-05-20
last_updated: 2026-05-20
problem_type: performance_issue
component: tooling
severity: high
symptoms:
  - "Android emulator shows an Application Not Responding dialog after app install and launch"
  - "`logcat` reports Input dispatching timed out while waiting for FocusEvent(hasFocus=true)"
  - "`logcat` reports App ANR on incremental package"
root_cause: missing_workflow_step
resolution_type: workflow_improvement
related_components:
  - android-emulator
  - maui-debug-run
  - main-page-xaml
tags:
  - android
  - emulator
  - anr
  - incremental-install
  - sentry
  - deploy-script
  - lazy-load
---

# Disable Android Incremental Install For Emulator ANR

## Problem

After a successful Debug build/install/launch through `scripts/agent-loop/Deploy-AndCapture.ps1`, the Android emulator could show `Retro Scientific Calculator isn't responding`. Build and install exited successfully, but the app became unresponsive shortly after the first screen appeared.

## Symptoms

- `Deploy-AndCapture.ps1 -Action run -Target emulator` reported `buildExit=0`, `installExit=0`, and `launchExit=0`.
- The install output said `Performing Incremental Install`.
- `logcat` included `Input dispatching timed out ... Waited 5006ms for FocusEvent(hasFocus=true)`.
- `logcat` also included `App ANR on incremental package com.seongji.retroscicalc which is 100% loaded`.

## What Didn't Work

Changing LCD label alignment and padding did not address the ANR. The screenshot looked like a UI problem, but the failing signal was an Android input dispatch timeout after package launch, not a layout assertion or XAML parse failure.

## Solution

Force the deploy loop to avoid Android incremental install:

```powershell
& $AdbPath -s $serial install --no-incremental -r $apk
```

Add a regression test that reads `scripts/agent-loop/Deploy-AndCapture.ps1` and asserts the install command includes `--no-incremental`. Also document the rule in `docs/agents/emulator-loop.md` so future agents do not reintroduce plain `adb install -r`.

Keep Sentry out of default local builds unless it is explicitly enabled:

```xml
<RetroSciCalcEnableSentry Condition="'$(RetroSciCalcEnableSentry)' == ''">false</RetroSciCalcEnableSentry>
<PackageReference Include="Sentry.Maui" Version="5.13.0" Condition="'$(RetroSciCalcEnableSentry)' == 'true'" />
```

Guard `UseSentry` behind the matching compile constant so default Debug APKs do not extract Sentry native libraries during installation.

Move the expanded history overlay out of the first-screen `MainPage.xaml` tree and create it only when `MainViewModel.IsHistoryExpanded` first becomes true. Keep an empty `OverlayHost` in `MainPage.xaml`, add the `HistoryOverlayView` at runtime, and bind it to the existing `MainViewModel`.

Apply the same pattern to the first-run coachmark overlay. Keep the coachmark markup in `Views/CoachmarkOverlayView.xaml`, create it from `MainPage.EnsureCoachmarkOverlay()` only when `MainViewModel.IsCoachmarkVisible` becomes true, and update its `BindingContext` if the page context changes after creation.

Keep persisted history loading split by first-screen need. `MainViewModel.LoadHistoryAsync()` should load repository entries into the calculator and refresh only the LCD mini preview during startup. Defer rebuilding `ExpandedHistory` until `OpenHistoryCommand` runs, then call `RefreshHistory(force: true, updateExpandedHistory: true)` so the visible history sheet is fully populated when the user opens it.

Cache the three mini-history label lines when `MiniHistoryPreview` changes. The first screen binds `MiniHistoryLine1`, `MiniHistoryLine2`, and `MiniHistoryLine3`; each getter should return a cached string instead of splitting the same preview text repeatedly during binding.

Trim unused application-level styles from `App.xaml`. In this project the mobile calculator uses the `Classic*` and `Landscape*` button styles; older `CalculatorKeyStyle`, `NumberKeyStyle`, `FunctionKeyStyle`, `OperatorKeyStyle`, `AccentKeyStyle`, and `ToolPageButtonStyle` entries were no longer referenced by mobile XAML and only added resource dictionary work at startup.

## Why This Works

The emulator ANR was tied to the package being installed through Android's incremental path. Disabling incremental install changed the deploy output to `Performing Streamed Install`; the subsequent capture showed the calculator screen without the ANR dialog. Warm launch remained responsive at about 0.4 seconds, confirming the already-running app was usable.

Sentry was not the ANR root cause, but default inclusion added unnecessary native library extraction and package weight when no DSN was configured. Making Sentry opt-in keeps local Debug and normal emulator verification lean while preserving the option to build with Sentry using `-p:RetroSciCalcEnableSentry=true`.

The expanded history overlay contains a `CollectionView`, swipe actions, search controls, and orientation visual states. Keeping that tree in `MainPage.xaml` makes first-screen XAML compilation and runtime initialization pay for UI the user may not open. Deferring it preserves the same history behavior while reducing the initial page tree.

The coachmark is smaller than the history overlay, but it is also a conditional secondary surface. Moving it out of `MainPage.xaml` keeps startup focused on the calculator surface and makes future overlay additions follow the same lazy-creation rule.

The mini history preview needs only a few formatted lines for the LCD. Rebuilding the full expanded history collection during startup creates item view models for a hidden sheet and fires collection notifications before the user asks for that workflow. Deferring that collection keeps startup work closer to what is actually visible.

Caching the split mini-history lines avoids repeated small allocations on the first-screen binding path. It is not the main launch bottleneck, but it protects the already optimized startup path from reintroducing avoidable per-label work.

Removing unused application resources keeps the startup dictionary smaller. This does not replace the larger XAML-tree reductions, but it is a low-risk way to stop paying for styles that no current mobile page can resolve.

## Prevention

- Keep `Deploy-AndCapture.ps1` as the single installation path for emulator and device work.
- Keep `--no-incremental` in the script's install command.
- Keep `Sentry.Maui` conditional unless a release or telemetry validation build explicitly enables it.
- Keep heavy overlays and secondary workflows out of the initial `MainPage.xaml` tree unless they are visible on first launch.
- Add XAML structure tests for deferred overlays so hidden secondary UI does not quietly move back into `MainPage.xaml`.
- Add view model tests for startup data paths: persisted history should update the mini preview immediately, but expanded history should populate only when `HIST` opens.
- Keep mini-history line bindings backed by cached fields so each label getter is allocation-light.
- Guard `App.xaml` against unused legacy style keys so old styling systems do not creep back into startup resources.
- When diagnosing ANR after install, check `logcat` for both `Input dispatching timed out` and `incremental package`.
- Treat remaining slow cold-start times separately from ANR removal; a successful no-ANR launch can still have startup performance work left.

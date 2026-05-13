---
title: Paid Play Store Launch Execution Plan
type: launch-plan
status: active
date: 2026-05-13
source: C:\Users\user\.claude\plans\spicy-fluttering-yeti.md
---

# Paid Play Store Launch Execution Plan

## Goal

Execute the full Claude paid-launch plan without cutting the feature scope: single Android app, Free + Pro unlock by one-time IAP, Play Store launch, and enough polish to justify a paid calculator.

The target is not "quick release." The target is a calculator that can survive paid-user judgment.

---

## Product Decision

Use one app:

- Free: usable scientific calculator with limits.
- Pro: one-time `pro_unlock` purchase.
- Launch price: first 2 weeks at KRW 2,500.
- Regular price: KRW 3,900.
- Subscription: no.
- Separate paid app: no.

Free/Pro split follows Claude's plan:

- Free includes basic/scientific calculator, 20 history entries, one Casio Green theme, memo, and ads if enabled.
- Pro unlocks ad removal, unlimited history, CSV export, themes, unit conversion, statistics, graph, widget, base conversion, expanded scientific functions, and precision features.

---

## Non-Negotiable Rules

- Finish the current `feat/mobile-history-live-layout` branch first before starting paid-launch work.
- Do not upload to Play Console until `ApplicationId` is final.
- Build Play releases as AAB, not APK.
- Continue building signed ARM64 APKs for Galaxy sideload testing, but Play Store upload uses AAB.
- Emulator verification is mandatory after every mobile UI milestone.
- Galaxy-oriented Release build verification remains mandatory before each handoff.
- Core math changes require unit tests first.
- IAP and ads must be tested through Play Console tracks, not only local mocks.
- No feature is marked done until portrait, landscape, and at least one Galaxy-like emulator run are checked.

---

## Phase 0 — Stabilize Current Branch

**Purpose:** Avoid building the paid product on top of half-finished mobile layout work.

**Work:**

- Finish live result preview, comma formatting, landscape layout, individual history delete, and full-clear confirmation.
- Keep the incomplete expression rule: `1000+2+(` must keep `= 1,002`, not fall back to `0`.
- Run core tests, Android build, Release ARM64 APK publish, and emulator checks.
- Commit or otherwise checkpoint the branch before paid-launch changes begin.

**Exit gate:**

- `dotnet test` passes.
- Android build passes.
- Release signed ARM64 APK exists for Galaxy testing.
- Emulator confirms portrait and landscape behavior.

---

## Phase 1 — Identity, Signing, Icon, Store Foundation

**Purpose:** Lock the irreversible Play Store foundation first.

**Work:**

- Decide final `ApplicationId`.
- Update `src/ScientificCalculator.Mobile/ScientificCalculator.Mobile.csproj`.
- Set display version to `1.0.0`, version code to `1`.
- Prepare upload keystore and backup it in at least two safe places.
- Convert Play release pipeline to signed AAB.
- Rework app icon and splash into the Casio LCD concept.
- Confirm target SDK satisfies current Play requirements.
- Draft privacy policy page and store contact email.

**Files:**

- `src/ScientificCalculator.Mobile/ScientificCalculator.Mobile.csproj`
- `src/ScientificCalculator.Mobile/Platforms/Android/AndroidManifest.xml`
- `src/ScientificCalculator.Mobile/Resources/AppIcon/appicon.svg`
- `src/ScientificCalculator.Mobile/Resources/AppIcon/appiconfg.svg`
- `src/ScientificCalculator.Mobile/Resources/Splash/splash.svg`

**Exit gate:**

- Release AAB builds.
- Release ARM64 APK builds for Galaxy testing.
- `aapt dump badging` confirms final package name, version, SDK, and ARM64 native code.
- Icon and splash no longer look like default MAUI assets.

---

## Phase 2 — Core Math Upgrade

**Purpose:** Make the app feel like a real paid scientific calculator, not a styled basic calculator.

**Work:**

- Add inverse trig: `asin`, `acos`, `atan`.
- Add hyperbolic functions: `sinh`, `cosh`, `tanh`, plus inverse variants if feasible.
- Add base conversion: DEC, HEX, BIN, OCT.
- Add precision handling for common special angles such as 30, 45, and 60 degrees.
- Keep parser behavior backward compatible.

**Files:**

- `src/Calculator.Core/StandardCalculatorEngine.cs`
- `src/Calculator.Core/ExpandedScientificFunctions.cs`
- `src/Calculator.Core/HighPrecisionTrig.cs`
- `src/Calculator.Core/BaseConverter.cs`
- `tests/Calculator.Core.Tests/ExpandedScientificFunctionsTests.cs`
- `tests/Calculator.Core.Tests/HighPrecisionTrigTests.cs`
- `tests/Calculator.Core.Tests/BaseConverterTests.cs`

**Exit gate:**

- Existing calculator tests still pass.
- New tests cover each added function.
- `sin(30)` in DEG mode gives a clean `0.5`.
- Overflow/error behavior is graceful.

---

## Phase 3 — Settings, Localization, Accessibility, Haptics

**Purpose:** Remove the "unfinished app" feeling.

**Work:**

- Replace the one-line settings alert with a real Settings page.
- Add Korean and English resource files.
- Move user-facing strings into resources.
- Add haptic toggle and service.
- Add accessibility descriptions for calculator keys and major controls.
- Add Privacy Policy, version, Pro upgrade, and restore purchase entry points.

**Files:**

- `src/ScientificCalculator.Mobile/Pages/SettingsPage.xaml`
- `src/ScientificCalculator.Mobile/Pages/SettingsPage.xaml.cs`
- `src/ScientificCalculator.Mobile/Resources/Strings/AppResources.resx`
- `src/ScientificCalculator.Mobile/Resources/Strings/AppResources.ko.resx`
- `src/ScientificCalculator.Mobile/Services/HapticService.cs`
- `src/ScientificCalculator.Mobile/MainPage.xaml`
- `src/ScientificCalculator.Mobile/MainPage.xaml.cs`
- `src/ScientificCalculator.Mobile/AppShell.xaml`

**Exit gate:**

- Settings opens as a real page.
- Korean and English UI can be verified.
- TalkBack can identify key buttons.
- Haptic toggle works.
- Emulator portrait/landscape checks pass.

---

## Phase 4 — Themes and Pro History

**Purpose:** Add visible paid value that users can understand immediately.

**Work:**

- Split current visual resources into theme dictionaries.
- Add Casio Green, Pure Dark, Solar Light, and Sepia.
- Persist selected theme.
- Lock non-default themes behind Pro.
- Make history limit configurable.
- Add unlimited or high-limit history for Pro.
- Add CSV export/share for Pro.

**Files:**

- `src/ScientificCalculator.Mobile/Resources/Themes/Casio.xaml`
- `src/ScientificCalculator.Mobile/Resources/Themes/Dark.xaml`
- `src/ScientificCalculator.Mobile/Resources/Themes/Light.xaml`
- `src/ScientificCalculator.Mobile/Resources/Themes/Sepia.xaml`
- `src/ScientificCalculator.Mobile/Services/ThemeService.cs`
- `src/ScientificCalculator.Mobile/Services/HistoryExportService.cs`
- `src/Calculator.Core/StandardCalculatorEngine.cs`
- `src/ScientificCalculator.Mobile/Pages/SettingsPage.xaml`
- `src/ScientificCalculator.Mobile/Pages/SettingsPage.xaml.cs`

**Exit gate:**

- Theme swap works without restart.
- Theme persists after restart.
- Free users see locked Pro themes.
- Pro mode can export CSV.
- 200+ history entries do not break the UI.

---

## Phase 5 — Unit Conversion and Statistics

**Purpose:** Add practical premium tools that are easier to ship reliably than CAS.

**Work:**

- Add unit converter page.
- Add length, weight, temperature, area, volume, time, speed, and data units.
- Add statistics engine.
- Add statistics page for list input and result table.
- Add Pro lock routing for both pages.

**Files:**

- `src/Calculator.Core/UnitConverter.cs`
- `src/Calculator.Core/StatisticsEngine.cs`
- `src/ScientificCalculator.Mobile/Pages/UnitConverterPage.xaml`
- `src/ScientificCalculator.Mobile/Pages/UnitConverterPage.xaml.cs`
- `src/ScientificCalculator.Mobile/Pages/StatisticsPage.xaml`
- `src/ScientificCalculator.Mobile/Pages/StatisticsPage.xaml.cs`
- `tests/Calculator.Core.Tests/UnitConverterTests.cs`
- `tests/Calculator.Core.Tests/StatisticsEngineTests.cs`

**Exit gate:**

- Core tests prove conversions and statistics.
- UI works in Korean and English.
- Free lock and Pro access both work.
- Emulator portrait/landscape checks pass.

---

## Phase 6 — IAP, Entitlement, Ads

**Purpose:** Turn the app into a real Free/Pro product.

**Work:**

- Add entitlement abstraction.
- Implement Play Billing-backed Pro unlock.
- Add restore purchases.
- Add cached entitlement for offline use.
- Add Pro upgrade page.
- Add AdMob banner path for Free users, if policy setup is ready.
- Hide ads immediately after Pro unlock.
- Register Play Console product `pro_unlock`.

**Important risk:** Billing plugin must support current Google Play Billing Library requirements. Verify this before implementation becomes dependent on it.

**Files:**

- `src/ScientificCalculator.Mobile/Services/IEntitlementService.cs`
- `src/ScientificCalculator.Mobile/Services/PlayBillingEntitlementService.cs`
- `src/ScientificCalculator.Mobile/Services/CachedEntitlementService.cs`
- `src/ScientificCalculator.Mobile/Services/AdService.cs`
- `src/ScientificCalculator.Mobile/Pages/ProUpgradePage.xaml`
- `src/ScientificCalculator.Mobile/Pages/ProUpgradePage.xaml.cs`
- `src/ScientificCalculator.Mobile/MainPage.xaml`
- `src/ScientificCalculator.Mobile/MauiProgram.cs`

**Exit gate:**

- License tester can purchase Pro without real charge.
- Restore purchase works.
- App restart preserves entitlement.
- Refund/revoked purchase behavior is tested if Play Console allows it.
- Data Safety declaration matches actual SDKs.

---

## Phase 7 — Widget and Graph

**Purpose:** Complete Claude's premium feature promise.

**Work:**

- Add Android home widget.
- Add graph page with `f(x)` input.
- Extend parser or evaluation path to support variable `x`.
- Add pan and zoom.
- Keep graph numeric-only; no symbolic CAS.
- Gate widget and graph behind Pro.

**Files:**

- `src/ScientificCalculator.Mobile/Platforms/Android/Widgets/QuickCalcWidget.cs`
- Android widget XML resources under `src/ScientificCalculator.Mobile/Platforms/Android/`
- `src/ScientificCalculator.Mobile/Pages/GraphPage.xaml`
- `src/ScientificCalculator.Mobile/Pages/GraphPage.xaml.cs`
- `src/Calculator.Core/StandardCalculatorEngine.cs`
- `tests/Calculator.Core.Tests/GraphExpressionTests.cs`

**Exit gate:**

- Widget can be added on emulator.
- Widget launches app and handles a simple calculation.
- Graph renders `x`, `x^2`, `sin(x)` without blank canvas.
- Graph page survives rotation.
- No crashes from invalid graph expressions.

---

## Phase 8 — Crash Reporting, QA, Store Assets

**Purpose:** Prepare for real users and review.

**Work:**

- Add crash reporting.
- Create Play Store screenshots.
- Create 512x512 icon and 1024x500 feature graphic.
- Finish Korean and English store descriptions.
- Finish privacy policy.
- Complete content rating.
- Complete Data Safety.
- Prepare closed testing instructions.
- Test on Galaxy-like emulator, tablet, and foldable-like viewport.

**Files:**

- `src/ScientificCalculator.Mobile/Services/CrashReportingService.cs`
- Store assets outside source tree or under a documented `docs/store-assets/` folder.
- `docs/play-store/privacy-policy.md`
- `docs/play-store/listing-ko.md`
- `docs/play-store/listing-en.md`
- `docs/play-store/tester-instructions.md`

**Exit gate:**

- Release AAB uploads to internal test track.
- Tester instructions are ready.
- Store listing has all required assets.
- No known crash on launch, purchase, restore, graph, widget, theme, or rotation flows.

---

## Phase 9 — Closed Test and Production Rollout

**Purpose:** Satisfy Play testing requirements and launch without a blind 100% rollout.

**Work:**

- Internal test first.
- Closed test with at least 12 testers if account requires it.
- Collect bugs and tester feedback.
- Fix launch blockers only.
- Promote to production gradually.

**Rollout:**

- 10% production rollout.
- Hold 3 days.
- 50% rollout.
- Hold 3 days.
- 100% rollout.

**Exit gate:**

- Crash rate acceptable.
- No billing or restore failures.
- No severe layout break on common Galaxy sizes.
- Store review approved.

---

## Work Order

Do not start all feature branches at once.

1. Finish and commit current live-preview/layout/history branch.
2. Build foundation branch: identity, signing, icon, AAB.
3. Build core math branch.
4. Build settings/localization/accessibility branch.
5. Build themes/history export branch.
6. Build unit/statistics branch.
7. Build IAP/ads branch.
8. Build widget/graph branch.
9. Build QA/store-assets/release branch.

Each branch must end with:

- `dotnet test`
- Android build
- Galaxy ARM64 signed APK publish for local phone install
- Emulator check for affected UI
- Short changelog entry

---

## First Three Decisions Needed

Before implementation begins, decide:

1. Final `ApplicationId`.
2. Final app name in Korean and English.
3. Whether ads are included in v1.0 Free or prepared but disabled until after launch.

My default recommendation if not otherwise decided:

- `ApplicationId`: use a domain or developer brand that can be owned long-term.
- Korean name: `레트로 공학 계산기`
- English name: `Retro Scientific Calculator`
- Ads: implement path, but ship v1.0 with ads disabled until Data Safety and AdMob behavior are fully verified.

---

## Definition of Done

The paid-launch plan is complete only when:

- Play Console has a production-ready AAB.
- `pro_unlock` purchase and restore are verified.
- Free and Pro behavior are both verified from a clean install.
- Store listing, privacy policy, Data Safety, and content rating are complete.
- Emulator and Galaxy install checks are complete.
- The exact release AAB and Galaxy signed APK paths are recorded.
- Known launch blockers are zero.

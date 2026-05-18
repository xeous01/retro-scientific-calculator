---
name: app-release-readiness-review
description: Use when the user asks whether this app is ready for Google Play release, asks for a launch readiness review, Play Store checklist, release-blocker review, or an app quality review. Separates administrative Play Store readiness from product quality readiness.
---

# App Release Readiness Review

Use this project-local skill to evaluate whether the calculator app is ready to release.

Always split the review into two tracks:

1. `Administrative Release Readiness`
2. `Product Quality Readiness`

Do not mix policy/store paperwork issues with app behavior issues. A release can be blocked by either track.

## Freshness Rule

Google Play policy, Play Console requirements, target API requirements, and store listing rules can change. When judging administrative readiness, verify current requirements from official Google/Android/Play Console sources before making a final release recommendation. If internet verification is unavailable, mark those items as `Unverified`.

## Project Context

This project is a .NET MAUI Android calculator app. Follow the repository SSOT for device work:

- Use `scripts/agent-loop/Deploy-AndCapture.ps1` for build, install, launch, stop, uninstall, package listing, and screenshots.
- For Galaxy phone release install checks, prefer Release ARM64 signed APK output under `src/ScientificCalculator.Mobile/bin/Release/net9.0-android/android-arm64/`.
- Verify important UI behavior on emulator when feasible, and on Galaxy phone when the user asks for phone upgrade/install.

## Output Summary

Start every review with:

- `Overall Release Decision`: `Ready`, `Ready With Notes`, `Hold`, or `Not Ready`
- `Administrative Readiness`: score out of 100 and decision
- `Product Quality Readiness`: score out of 100 and decision
- `Release Blockers`: short list, or `None found`
- `Unverified Items`: short list, or `None`

Decision guide:

- `Ready`: no known blockers, only minor optional improvements.
- `Ready With Notes`: releasable, but some non-blocking improvements remain.
- `Hold`: likely releasable after specific blockers are fixed or verified.
- `Not Ready`: core functionality, policy, stability, or release artifact readiness is insufficient.

## Administrative Release Readiness

Evaluate store/release administration separately:

- App identity: package id, app name, launcher icon, version name/code, signing.
- Release artifact: signed Release APK/AAB, correct ABI, target/min SDK, install compatibility.
- Play Console assets: short description, full description, screenshots, feature graphic, app category.
- Policy documents: privacy policy URL if data collection, permissions, data safety, ads declaration, account deletion if applicable.
- Ratings and distribution: content rating, target audience, countries, pricing, app access instructions.
- Testing/review: internal/closed test readiness, release notes, tester instructions.
- Compliance risks: sensitive permissions, data collection mismatch, misleading claims, crash-prone release build.

For each administrative issue, label severity:

- `Blocker`: cannot submit or likely policy rejection.
- `High`: likely review delay or user-visible store issue.
- `Medium`: should fix before release.
- `Low`: polish or documentation improvement.

## Product Quality Readiness

Evaluate the app itself separately:

- Core calculator correctness: arithmetic, scientific functions, angle mode, memory functions, expression editing, error handling.
- Repeated regression protection: especially `=` followed by new expression input, cursor/edit mode behavior, history memo editing, mini history ordering, CSV export encoding/time format, memory history visibility.
- UI quality: portrait/landscape layout, LCD spacing, button alignment, text overlap, tap targets, visual consistency.
- Usability: common workflows, discoverability, undo/back behavior, history use/edit/delete, settings/export flows.
- Data integrity: history persistence, note persistence, memory state behavior, export content, CSV Excel compatibility.
- Performance: cold start, calculator input latency, history rendering, Release build responsiveness.
- Stability: no crashes on launch, rotation, history expansion, export/share, settings navigation.
- Accessibility/basic compatibility: readable text, semantic labels where relevant, touch target size, emulator and Galaxy behavior.

## Regression And Tradeoff Risks

Always include a risk section. For every proposed fix or release recommendation, call out what existing behavior could break.

Pay special attention to previously repeated regressions:

- After pressing `=`, typing a digit/operator must start or continue the intended new expression, not unexpectedly remain trapped in edit/cursor mode.
- History memo editing must work from both the current calculation path and expanded history pencil path.
- Memory history entries should appear in full history and CSV, but not pollute mini history.
- CSV must preserve arithmetic symbols and notes in Excel.
- Landscape/portrait layout fixes must not create overlap or shift lower button rows.

## Verification Matrix

For each meaningful risk, include a verification row:

| Risk | Verification | Status |
| --- | --- | --- |
| Existing behavior that might break | Test command or manual device scenario | Pass/Fail/Unverified |

Prefer automated regression tests when practical. Use manual checks for visual/device-only behavior and mark them clearly.

## Evidence Rules

- Do not claim release readiness without fresh evidence.
- Cite exact commands, test counts, build/install result, APK path, screenshots, or manual scenarios checked.
- If a check was not run, mark it `Unverified`; do not infer it passed.
- Keep findings ordered by release impact: blockers first, then high/medium/low.

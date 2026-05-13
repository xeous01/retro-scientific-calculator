---
title: Claude Mobile Calculator Change Review and Integration Plan
type: review-integration
status: active
date: 2026-05-13
---

# Claude Mobile Calculator Change Review and Integration Plan

## Goal

Review the calculator changes being made in parallel by Claude, keep the best parts, avoid overwriting user or agent work, and ship a Galaxy-ready Android APK only after emulator verification.

---

## Current Baseline

The existing feature plan is `docs/plans/2026-05-13-001-feat-live-result-format-landscape-plan.md`.

That plan covers the main feature set:

- Live result preview before `=`
- Thousands separators in visible results and history
- Portrait and landscape layout improvements
- Per-history-item delete
- Full history clear confirmation
- Android emulator verification
- Release signed Android ARM64 APK for Samsung Galaxy phones

The extra requirement discovered during implementation is now explicit here:

- While the expression is incomplete, such as `1000+2+(`, the result display should keep the last valid preview or committed value until `=` is pressed. It must not fall back to `0`.

---

## Review Position

Claude may be editing the same files. Treat Claude's output as a candidate patch, not automatically authoritative.

Before accepting Claude changes:

- Inspect the actual diff, not only the summary.
- Preserve any user changes and existing working changes.
- Avoid broad rewrites of `MainPage.xaml` and `MainPage.xaml.cs` unless they clearly improve layout or correctness.
- Keep calculation state and history behavior in `Calculator.Core` when it is domain logic.
- Keep display formatting and responsive layout behavior in `ScientificCalculator.Mobile`.

---

## Acceptance Criteria

### Calculation Preview

- Typing `1000+2` shows `= 1,002` before pressing `=`.
- Typing `1000+2+(` after that keeps `= 1,002`, not `0` and not `Error`.
- Typing an incomplete expression from a fresh `0` state keeps the previous valid display until the expression becomes valid.
- Pressing `=` is still the only operation that writes a history entry.
- Preview must not mutate `lastAnswer`, current memo, expression state, error state, or history.

### Formatting

- Visible result labels use `,` thousands separators.
- Internal expressions remain parser-friendly and comma-free.
- Continuing from a committed result still evaluates correctly.
- History rows show formatted result text without corrupting stored history values.

### History

- One history item can be deleted without affecting the rest.
- Deleting a memo-bearing item does not change memos on neighboring items.
- Full `Clear` asks for confirmation.
- Canceling full `Clear` preserves all history.

### Layout

- Portrait remains usable on a Galaxy-sized phone.
- Landscape uses available width intentionally; LCD/toolbar/scientific area and keypad should not overlap.
- Scientific mode does not push controls off-screen in portrait or landscape.
- History overlay remains within the viewport in both orientations.

### Build and Device Verification

- Core tests pass.
- Android app builds.
- Android emulator verification is performed after UI changes.
- Final APK is Release signed Android ARM64 for Galaxy installation.
- Report the `*-Signed.apk` path under `src/ScientificCalculator.Mobile/bin/Release/<tfm>/android-arm64/`.

---

## Files To Review

- `src/Calculator.Core/StandardCalculatorEngine.cs`
- `tests/Calculator.Core.Tests/StandardCalculatorEngineTests.cs`
- `src/ScientificCalculator.Mobile/MainPage.xaml`
- `src/ScientificCalculator.Mobile/MainPage.xaml.cs`

Do not include the WPF app unless Claude changed it for a clearly related reason.

---

## Integration Units

### U1. Compare Claude Diff Against Current Working Tree

**Purpose:** Understand exactly what Claude changed before merging ideas.

**Checks:**

- Does Claude add or change preview evaluation?
- Does it mutate calculator state while previewing?
- Does it introduce comma-formatted strings into parser input?
- Does it replace existing layout structure wholesale?
- Does it remove memo, history, scientific mode, or tactile key behavior?

**Decision rule:** Keep small, behavior-focused changes. Reject broad rewrites unless they demonstrably improve emulator screenshots and do not regress existing behavior.

---

### U2. Lock Down Core Behavior

**Purpose:** Make preview and history behavior testable outside the UI.

**Expected coverage:**

- `TryPreviewExpression("1+2×3")` returns `7` with no history entry.
- `TryPreviewExpression("ANS×4")` uses the last committed answer without mutation.
- `TryPreviewExpression("1+")` returns false and leaves display/history unchanged.
- `TryPreviewExpression("1000+(")` returns false and leaves display/history unchanged.
- `DeleteHistoryEntry` removes only the matching history item.

**Decision rule:** If Claude's patch lacks these tests, add or keep them.

---

### U3. Preserve Last Valid Display During Incomplete Input

**Purpose:** Prevent the `(` input bug where the result display falls back to `0`.

**Design direction:**

- Store the last valid visible display text in the mobile page state.
- When preview succeeds, update that stored display text.
- When preview fails because the expression is incomplete, return the stored display text.
- When the expression is empty or result-locked after `=`, sync the stored display text from the committed calculator display.

**Manual scenario:**

- Input `1000+2`; expect `= 1,002`.
- Input `+(`; expect result still `= 1,002`.
- Press `=` only when syntactically complete; history should be created once.

---

### U4. Review Formatting Boundary

**Purpose:** Keep formatted display text separate from raw calculator state.

**Checks:**

- Core still stores results like `1002`, not `1,002`.
- `FormatForDisplay` applies grouping only when rendering visible labels.
- History view models or bindings expose formatted result text without rewriting stored history.
- Continue-from-result uses raw `calculator.Display`, not formatted label text.

**Decision rule:** Formatting belongs at the MAUI presentation boundary unless parser normalization is genuinely needed.

---

### U5. Review Responsive Layout

**Purpose:** Make sure landscape is intentionally designed rather than squeezed portrait UI.

**Checks:**

- Named layout containers are reused rather than duplicating the entire calculator.
- `Width > Height` or equivalent size-aware logic drives landscape layout.
- Fixed portrait sizes are not blindly reused in landscape.
- The history overlay has landscape width and height constraints.
- Button labels remain inside their touch targets.

**Decision rule:** Prefer a conservative two-column landscape adjustment over a large visual redesign.

---

### U6. Verify On Emulator and Build Galaxy APK

**Purpose:** Treat emulator/device verification as mandatory for mobile UI changes.

**Verification matrix:**

- Portrait: live preview, comma formatting, history delete, clear confirmation.
- Landscape: same expression and preview survive rotation.
- Incomplete input: `1000+2+(` keeps the previous valid result.
- Scientific: `sin(30)` previews correctly in DEG mode.
- History: per-item delete and full-clear confirmation work.

**Build expectation:**

- Build a Release signed APK for Android ARM64.
- Prefer the signed APK in `src/ScientificCalculator.Mobile/bin/Release/net9.0-android/android-arm64/`.

---

## Claude Patch Review Checklist

Use this checklist before accepting Claude's final patch:

- [ ] No unrelated file churn.
- [ ] No user-visible feature from the existing plan was removed.
- [ ] Core preview remains non-mutating.
- [ ] Incomplete expressions keep the last valid display.
- [ ] Comma formatting is display-only.
- [ ] History delete is single-entry and full clear is confirmed.
- [ ] Portrait and landscape are verified in emulator.
- [ ] Release signed Android ARM64 APK is produced.
- [ ] Any emulator or build failure is reported honestly instead of marked complete.

---

## Recommended Next Step

When Claude finishes or exposes its diff, review only these four surfaces first:

1. `src/Calculator.Core/StandardCalculatorEngine.cs`
2. `tests/Calculator.Core.Tests/StandardCalculatorEngineTests.cs`
3. `src/ScientificCalculator.Mobile/MainPage.xaml`
4. `src/ScientificCalculator.Mobile/MainPage.xaml.cs`

Then run the verification matrix above before deciding whether the patch is ready for Galaxy installation.

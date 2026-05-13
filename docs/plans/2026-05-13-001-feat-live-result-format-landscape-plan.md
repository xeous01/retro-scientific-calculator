---
title: Live Result Formatting and Landscape Layout Plan
type: feat
status: completed
date: 2026-05-13
---

# Live Result Formatting and Landscape Layout Plan

## Summary

Add a live preview result before `=` is pressed, format displayed numbers with thousands separators, and redesign the mobile calculator so portrait and landscape both feel intentional. The work should keep calculation logic in `Calculator.Core` and make the MAUI page choose a compact portrait layout or a wider landscape layout based on available size.

---

## Problem Frame

The current mobile calculator only updates the main result from the committed engine display, so users do not see the answer while typing an expression. Number formatting also omits group separators, and `MainPage.xaml` uses portrait-oriented fixed heights, margins, and a single vertical grid that can look broken in landscape.

---

## Assumptions

- The target surface is the MAUI Android app in `src/ScientificCalculator.Mobile`, not the WPF desktop app.
- Live result means "show a non-history preview while the current expression is syntactically complete enough to evaluate"; pressing `=` remains the only action that commits to history.
- Commas should appear in user-facing result text and history result text, while the parser should continue to store and evaluate invariant, comma-free expressions internally.

---

## Requirements

- R1. Show a calculated preview before `=` when the current expression can be evaluated.
- R2. Do not add history entries or clear the current memo when showing the live preview.
- R3. Format displayable numeric results with thousands separators, including negative and decimal values.
- R4. Keep expressions parser-friendly; commas must not break subsequent calculations, `ANS`, history restore, or continue-from-result behavior.
- R5. Make portrait and landscape layouts both usable on a Galaxy-sized phone viewport.
- R6. Preserve the existing Casio-like physical calculator style, tactile key behavior, history overlay, scientific panel, and memo flow.
- R7. When implementation is complete, verify on an Android emulator and produce a Release signed Android ARM64 APK suitable for a Samsung Galaxy phone.
- R8. Let users delete one calculation history entry without clearing the entire history.
- R9. Protect full history clearing with a confirmation prompt so `Clear` is not an accidental destructive action.

---

## Scope Boundaries

- No graphing, unit conversion, symbolic math, or new calculator modes.
- No localization beyond invariant numeric grouping using `,` as the thousands separator and `.` as the decimal separator.
- No change to the expression grammar except allowing display formatting to be stripped before evaluation if needed.
- No APK build in this planning step; APK build is part of implementation completion.
- No undo stack for history deletion in this iteration; deletion safety comes from targeted single-entry delete and full-clear confirmation.

---

## Context & Research

### Relevant Code and Patterns

- `src/Calculator.Core/StandardCalculatorEngine.cs`: owns expression state, result state, history commits, angle mode, and parsing.
- `src/ScientificCalculator.Mobile/MainPage.xaml.cs`: wires key presses, expression entry edits, display formatting, history persistence, and panel state.
- `src/ScientificCalculator.Mobile/MainPage.xaml`: currently defines a single portrait layout with fixed display height `188`, fixed history sheet height `600`, and a vertical keypad.
- `tests/Calculator.Core.Tests/StandardCalculatorEngineTests.cs`: existing behavior tests for expressions, history, errors, angle mode, and history restore.

### Institutional Learnings

- No project `docs/solutions/` learning was found for this exact issue.

---

## Recommended Design Direction

### Portrait

Keep the current calculator-body composition, but make the LCD display slightly smarter:

- Top mini history remains at the top of the LCD.
- Entry row shows the raw expression.
- Main result row shows either the committed result or the live preview.
- Live preview can be visually softer than committed result, for example `= 1,234` with slightly smaller text or muted color while typing.

### Landscape

Use a two-column calculator body instead of squeezing the portrait stack:

- Left column: LCD display, toolbar, scientific row, and compact history/memo area.
- Right column: primary keypad, using a wider 5-column or 6-column grid so buttons stay large enough.
- Keep the outer Casio shell full-height with smaller padding and reduced row spacing.
- The history overlay should use a width-constrained centered sheet in landscape instead of a tall bottom sheet with `HeightRequest="600"`.

This is preferable to simply scaling the portrait UI down because it preserves touch target size and makes the extra width useful.

---

## Key Technical Decisions

- Add a non-mutating evaluation path in `StandardCalculatorEngine`: Live preview should call a method like `TryPreviewExpression` instead of simulating `Press("=")`, because `Press("=")` commits history and mutates `lastAnswer`.
- Keep formatting at the presentation boundary: Core should return raw invariant numeric strings for state/history, while MAUI formats visible labels with commas.
- Strip display separators before expressions enter the parser: If continue-from-result or history restore puts a formatted number into the entry, normalize it before `calculator.SetExpression`.
- Drive orientation from available size: Use MAUI size changes or visual state triggers to switch layout when `Width > Height`, rather than relying only on platform orientation APIs.
- Replace fixed heights with responsive constraints: Fixed portrait values like LCD `188` and history sheet `600` should become portrait/landscape resources or size-aware assignments.
- Add history deletion as a first-class core operation: The UI should ask `StandardCalculatorEngine` to remove a matching history entry, then persist the updated history once the engine confirms deletion.
- Separate destructive actions visually: Keep `Clear` as the full-history action with confirmation, and place a small per-card delete action beside the existing memo action for single-entry deletion.

---

## Implementation Units

### U1. Add Non-Mutating Preview Evaluation

**Goal:** Let the app evaluate the current expression without committing history or changing the main calculator state.

**Requirements:** R1, R2, R4

**Dependencies:** None

**Files:**
- Modify: `src/Calculator.Core/StandardCalculatorEngine.cs`
- Test: `tests/Calculator.Core.Tests/StandardCalculatorEngineTests.cs`

**Approach:**
- Expose a method that evaluates a supplied expression with the current angle mode and last answer.
- Return a success/error shape or a nullable string so incomplete expressions do not become noisy UI errors.
- Ensure the method does not alter `currentExpression`, `currentEntry`, `lastAnswer`, `hasError`, `history`, or `nextHistoryNote`.

**Execution note:** Test first, because the important guarantee is "preview has no side effects."

**Test scenarios:**
- Happy path: expression `1+2×3` previews `7` before pressing `=`.
- Integration: after previewing `1+2`, history remains empty until `=`.
- Edge case: `ANS×4` previews using the last committed answer.
- Error path: incomplete expression `1+` does not mutate display/history and can be treated as no preview.

**Verification:**
- Core tests prove preview calculation and side-effect isolation.

---

### U2. Apply Comma Formatting to Visible Results

**Goal:** Display numbers as `1,234`, `1,234.56`, and `-1,234` while keeping internal expressions parseable.

**Requirements:** R3, R4

**Dependencies:** U1

**Files:**
- Modify: `src/ScientificCalculator.Mobile/MainPage.xaml.cs`
- Test: `tests/Calculator.Core.Tests/StandardCalculatorEngineTests.cs` only if parser normalization moves into core; otherwise manual/mobile verification covers presentation formatting.

**Approach:**
- Update `FormatDecimalForDisplay` to use grouped invariant formatting and preserve decimal precision within the existing display length guard.
- Add a normalization helper in the app layer before `SetExpression` if formatted display strings can flow back into expression input.
- Apply the same formatter to history result binding if history cards should show commas.

**Test scenarios:**
- Happy path: `1000+234` shows `= 1,234` live and `1,234` after `=`.
- Edge case: `1234.5` shows `1,234.5`, not `1,234.500`.
- Edge case: long values reduce font size or truncate predictably without losing the integer grouping.
- Integration: continuing from a formatted result into `+1` evaluates correctly.

**Verification:**
- Manual app check confirms result label, history card, and continue-from-result behavior.

---

### U3. Wire Live Preview into the Mobile Display

**Goal:** Show the live result before `=` while preserving the existing committed result behavior.

**Requirements:** R1, R2, R6

**Dependencies:** U1, U2

**Files:**
- Modify: `src/ScientificCalculator.Mobile/MainPage.xaml`
- Modify: `src/ScientificCalculator.Mobile/MainPage.xaml.cs`

**Approach:**
- Track whether the displayed value is a live preview or committed result.
- On key press and `ExpressionEntry_TextChanged`, evaluate preview when the expression is non-empty and not already result-locked.
- Show preview in `ResultDisplay` with an `=` prefix or a secondary preview label; recommended: secondary label if spacing permits, `= 1,234` in the main result row if keeping one-line LCD.
- Keep `=` press behavior unchanged: commit to history, save history, clear memo if a new history entry was added.

**Test scenarios:**
- Happy path: typing `1`, `+`, `2` shows a preview once the expression is valid.
- Edge case: typing `1+` keeps the previous committed result or neutral display without showing `Error`.
- Integration: pressing `=` after seeing preview creates exactly one history entry.
- Integration: editing the entry manually refreshes preview.

**Verification:**
- Manual app check confirms no duplicate history entries and no premature memo clearing.

---

### U4. Introduce Responsive Portrait/Landscape Layout

**Goal:** Make the calculator usable and visually intentional in landscape.

**Requirements:** R5, R6

**Dependencies:** None

**Files:**
- Modify: `src/ScientificCalculator.Mobile/MainPage.xaml`
- Modify: `src/ScientificCalculator.Mobile/MainPage.xaml.cs`

**Approach:**
- Name the major layout containers: shell, LCD, toolbar, scientific panel, keypad, and history overlay sheet.
- Add size-change handling that toggles an `isLandscapeLayout` state based on width and height.
- In portrait, keep the current vertical zones with refined responsive heights.
- In landscape, re-parent or duplicate layout containers carefully into a two-column grid. Prefer named reusable grids and code-behind layout switching over two fully duplicated calculator UIs.
- Reduce outer padding, display height, row spacing, and button font sizes only enough to avoid clipping.

**Test scenarios:**
- Portrait: all rows remain visible; button labels fit; history overlay opens from bottom.
- Landscape: LCD and keypad are side by side; all buttons are reachable; no text overlaps.
- Scientific mode: extra scientific keys do not push the numeric keypad off-screen in either orientation.
- History overlay: sheet stays inside viewport in both orientations.

**Verification:**
- Run the app on Android emulator or device in portrait and landscape and capture screenshots for comparison.

---

### U5. Final Visual QA and Regression Check

**Goal:** Confirm the feature works as a calculator, not just as code.

**Requirements:** R1-R9

**Dependencies:** U1-U4, U6

**Files:**
- Modify as needed based on visual QA findings in `src/ScientificCalculator.Mobile/MainPage.xaml` and `src/ScientificCalculator.Mobile/MainPage.xaml.cs`

**Approach:**
- Exercise common calculations, long numbers, decimals, errors, history, memo, scientific mode, and orientation changes.
- Tune font sizes and layout constraints based on real screenshots.
- Keep any tuning scoped to the mobile app unless a core formatting bug appears.

**Test scenarios:**
- `999999+1` previews and commits as `1,000,000`.
- `1000÷3` remains readable and does not overflow badly.
- `sin(30)` previews `0.5` in degree mode.
- Rotate while editing `1234+5`; expression and preview survive.
- Delete one history item; neighboring history items and their memos remain.
- Try full history `Clear`; cancellation preserves all entries and confirmation removes all entries.

**Verification:**
- `dotnet test` passes.
- Android emulator run confirms live preview, comma formatting, portrait layout, and landscape layout on a Galaxy-like viewport.
- Release signed Android ARM64 APK is built for Galaxy installation and the exact `*-Signed.apk` path under `bin\Release\<tfm>\android-arm64\` is reported.

---

## Risks & Dependencies

| Risk | Mitigation |
|------|------------|
| Preview evaluation accidentally mutates state | Cover with core tests before wiring UI |
| Comma-formatted values break parser input | Keep internal values comma-free and normalize any display text before expression evaluation |
| Landscape refactor duplicates too much XAML | Prefer shared named containers and stateful layout switching |
| Fixed-height history overlay clips in landscape | Replace fixed sheet height with responsive max height or orientation-specific values |
| Incomplete expressions flash `Error` while typing | Treat preview failures as "no preview" until `=` is pressed |
| Emulator or APK toolchain is unavailable locally | Report the blocker clearly, still run all available tests/builds, and do not claim emulator/APK verification succeeded |
| Users accidentally clear all history while intending to delete one row | Add per-row delete and require confirmation for full clear |

---

### U6. Add Safe History Deletion Controls

**Goal:** Support deleting one history entry at a time and make full clear harder to trigger accidentally.

**Requirements:** R8, R9

**Dependencies:** None

**Files:**
- Modify: `src/Calculator.Core/StandardCalculatorEngine.cs`
- Modify: `src/ScientificCalculator.Mobile/MainPage.xaml`
- Modify: `src/ScientificCalculator.Mobile/MainPage.xaml.cs`
- Test: `tests/Calculator.Core.Tests/StandardCalculatorEngineTests.cs`

**Approach:**
- Add a core deletion method that removes exactly the matching history entry and reports whether anything changed.
- In the expanded history card, add a small delete action next to the memo action.
- On per-entry delete, remove only that item, save history, refresh the list, and keep the history overlay open.
- On `Clear`, show a confirmation prompt before calling `calculator.ClearHistory()`.

**Execution note:** Test first for the core deletion behavior before wiring the UI.

**Test scenarios:**
- Happy path: deleting the middle entry removes only that entry.
- Edge case: deleting an entry with a memo does not affect other memo-bearing entries.
- Error path: deleting a stale/nonexistent entry returns false and leaves history unchanged.
- Integration: after single deletion, `LoadHistory` can restore the remaining entries in the same order.

**Verification:**
- Core tests prove single-entry deletion behavior.
- Manual emulator check confirms the card delete button and full-clear confirmation behave correctly.

---

## Sources & References

- Related code: `src/Calculator.Core/StandardCalculatorEngine.cs`
- Related code: `src/ScientificCalculator.Mobile/MainPage.xaml`
- Related code: `src/ScientificCalculator.Mobile/MainPage.xaml.cs`
- Related tests: `tests/Calculator.Core.Tests/StandardCalculatorEngineTests.cs`
- Prior project plan: `docs/superpowers/plans/2026-05-10-scientific-calculator.md`

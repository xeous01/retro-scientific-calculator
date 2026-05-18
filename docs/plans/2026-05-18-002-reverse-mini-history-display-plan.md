---
title: Mini History Order And Memory Indicator Cleanup
created: 2026-05-18
status: completed
type: fix
---

# Mini History Order And Memory Indicator Cleanup Plan

## Problem Frame

The LCD mini history currently shows the newest calculation at the top. The requested behavior is the opposite visual direction: older visible entries should appear above, and the newest visible entry should appear at the bottom of the mini history area.

Long mini-history expressions can also collide visually with the LCD status labels. The previous display had both `MEM` and `M`, which is confusing and redundant. The user decision is:

- remove the memo-note indicator from the LCD,
- use a single `M` indicator for the calculator memory register,
- keep `DEG` / `RAD` as the angle-mode status.

The compact status area can still sit beneath the tools/history icons if needed, but it should now contain only calculator-state indicators that matter: memory register `M` and angle mode.

This should affect only the compact LCD mini history preview, not the expanded history sheet, persistence order, CSV export order, or calculator history semantics.

## Scope

Change the ordering used for `MiniHistoryPreview` / `MiniHistoryLine1..3`, remove the LCD memo-note indicator, rename/repoint the memory-register indicator to `M`, and adjust only the LCD status-strip placement needed to prevent overlap with long mini-history text.

Likely files:
- `src/Calculator.Core/HistoryPreviewFormatter.cs`
- `tests/Calculator.Core.Tests/HistoryPreviewFormatterTests.cs`
- `src/ScientificCalculator.Mobile/MainPage.xaml`
- possibly `src/ScientificCalculator.Mobile/ViewModels/MainViewModel.cs` if the reversal is better kept at the view-model display layer
- possibly `tests/ScientificCalculator.Mobile.Tests/ViewModels/MainViewModelTests.cs` for a view-model-level assertion
- `tests/ScientificCalculator.Mobile.Tests/ViewModels/SecondModeAndMemoryViewModelTests.cs`

Do not change:
- `ExpandedHistory` ordering
- saved history order in `IHistoryRepository`
- delete/use-history behavior
- CSV export behavior
- LCD tools/history icon commands or icon glyphs
- memo/note editing itself, unless later explicitly requested
- result/expression layout outside the status-label collision fix

## Key Decisions

1. Prefer making the display-order rule explicit in `HistoryPreviewFormatter` rather than reversing XAML bindings.

Reason: `MainPage.xaml` binds `MiniHistoryLine1`, `MiniHistoryLine2`, and `MiniHistoryLine3` to fixed top/middle/bottom rows. The order is data behavior, not layout behavior. Keeping it in the formatter makes the desired visual rule testable without device UI automation.

2. Use `M` as the only LCD memory-register indicator.

Reason: calculators conventionally use `M` to mean a value exists in memory. Showing both `MEM` and `M` creates unnecessary ambiguity.

3. Remove the memo-note LCD indicator.

Reason: the user does not want a separate note-status mark in the LCD. The memo button/dialog can remain as a feature, but the LCD should not reserve space or show a symbol for it.

4. Move remaining LCD status text below the upper-right icons only if it helps avoid overlap.

Reason: the collision happens because long formulas need horizontal room. Shrinking text would make the history less readable; relocating compact `M` / `DEG` under the small icons preserves readability and gives the history line a cleaner lane.

5. Keep the tools/history icons at the top-right.

Reason: the user specifically pointed to the icon area as the anchor. The icons should remain easy to find; only the status labels move beneath or near that icon cluster.

## Implementation Units

### U1: Define Mini Preview Ordering Contract

Files:
- `src/Calculator.Core/HistoryPreviewFormatter.cs`
- `tests/Calculator.Core.Tests/HistoryPreviewFormatterTests.cs`

Change:
- Update `BuildMiniPreview` so it still selects the most recent entries within the line limit, but returns the visible lines in top-to-bottom reading order with the newest selected entry last.
- Rename/update tests so the expected order is clear: for entries `[newest, older1, older2]`, the returned preview should render `[older2, older1, newest]` when all fit.

Test scenarios:
- Three short entries with `maxLines: 3` render oldest of the selected entries on line 1 and newest on line 3.
- More entries than available lines still use the most recent entries, but display those selected entries oldest-to-newest.
- Wrapped multi-line newest entry remains grouped and appears at the bottom when it fits.
- If one wrapped entry consumes all available lines, the formatter still returns that entry’s wrapped lines in natural top-to-bottom order.

### U2: Preserve Main ViewModel and Expanded History Behavior

Files:
- `src/ScientificCalculator.Mobile/ViewModels/MainViewModel.cs`
- `tests/ScientificCalculator.Mobile.Tests/ViewModels/MainViewModelTests.cs`

Change:
- Keep `RefreshHistory` feeding calculator history into the formatter as it does now unless U1 needs a clearer display-specific call.
- Add or update a view-model test only if existing core formatter tests are not enough to catch the LCD behavior through `MiniHistoryPreview`.

Test scenarios:
- After multiple calculations, `ExpandedHistory[0]` remains the newest entry.
- `MiniHistoryPreview` places the newest visible calculation on the last displayed line.
- Existing search/delete/use-history behavior remains unchanged.

### U3: Simplify LCD Memory and Memo Indicators

Files:
- `src/ScientificCalculator.Mobile/ViewModels/MainViewModel.cs`
- `src/ScientificCalculator.Mobile/MainPage.xaml`
- `tests/ScientificCalculator.Mobile.Tests/ViewModels/SecondModeAndMemoryViewModelTests.cs`
- possibly `tests/ScientificCalculator.Mobile.Tests/ViewModels/MainViewModelTests.cs`

Change:
- Change `MemoryIndicatorText` from `"MEM"` to `"M"` when `HasMemoryRegister` is true.
- Remove `LcdMemoIndicator` from the LCD status strip.
- Remove the `HasMemo`-driven LCD glow/indicator behavior from the display area.
- Keep `HasMemo`, `CurrentMemo`, `EditMemoCommand`, and history-note behavior intact unless the user separately asks to remove the memo feature itself.

Test scenarios:
- Pressing `M+` sets `HasMemoryRegister` true and `MemoryIndicatorText == "M"`.
- Pressing `MC` clears `HasMemoryRegister` and returns an empty `MemoryIndicatorText`.
- Creating a current memo no longer causes an LCD `M` memo-note indicator to appear.
- Memo note still applies to the next history entry if the memo feature remains in scope.

### U4: Reposition Remaining LCD Status Labels Under Icons

Files:
- `src/ScientificCalculator.Mobile/MainPage.xaml`

Change:
- Refactor `LcdStatusStrip` so the tools/history icon buttons remain in the top-right.
- Move the remaining `LcdMemoryIndicator` (`M`) and `Lcd_AngleIndicator` (`DEG` / `RAD`) into a compact row/stack beneath those icons if needed.
- Keep the status label font small and muted, and avoid expanding the status cluster into the mini-history text lane.
- Ensure the status cluster remains above the divider and does not collide with expression/result rows.

Test scenarios:
- A long first mini-history line does not overlap `M`, `DEG` / `RAD`, tools, or history icons.
- `DEG`/`RAD` remains visible after toggling angle mode.
- The memory indicator is visible only when the memory register has a value.
- No memo-note indicator appears in the LCD when a current memo exists.
- The tools/history buttons remain tappable and visually anchored at the upper-right.

### U5: Visual Verification

Files:
- `scripts/agent-loop/Deploy-AndCapture.ps1`
- `docs/quality/ui-evidence/`

Change:
- Use the project SSOT script only for app run/capture.
- Create or load at least three history entries, then capture the LCD.

Test scenarios:
- In the LCD mini history, the top line is older than the bottom line.
- The newest visible calculation is closest to the expression/result divider area.
- Long formulas do not overlap the relocated status labels or icon cluster.
- The LCD shows `M`, not `MEM`, for calculator memory state.
- The LCD does not show a separate memo-note `M`.
- No text overlap or clipping appears after the ordering and status-placement changes.

## Verification

Run targeted tests for:
- `HistoryPreviewFormatterTests`
- any touched `MainViewModel` tests

Then run the app through `Deploy-AndCapture.ps1` and capture the LCD mini history state.

Visual verification should include at least one long expression history entry that previously reached toward `MEM` / `DEG`.
Also verify a memory-register state so the single `M` indicator is visible.

## Risk

The main risk is accidentally reversing the source history collection and changing expanded history behavior. Avoid this by keeping reversal local to the mini preview formatter/output and asserting expanded history order separately if view-model code changes.

The layout risk is moving status labels so far down that they compete with the expression row. Avoid this by keeping the status cluster compact and anchored under the upper-right icon pair, not centered across the LCD.

The product risk is confusing "remove memo-note indicator" with "remove memo feature." This plan removes only the LCD status mark for notes. The memo button and note-on-history behavior stay unless explicitly removed in a separate request.

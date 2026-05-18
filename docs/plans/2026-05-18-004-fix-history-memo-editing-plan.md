![1779082125799](image/2026-05-18-004-fix-history-memo-editing-plan/1779082125799.png)![1779089258338](image/2026-05-18-004-fix-history-memo-editing-plan/1779089258338.png)![1779093739140](image/2026-05-18-004-fix-history-memo-editing-plan/1779093739140.png)![1779093759930](image/2026-05-18-004-fix-history-memo-editing-plan/1779093759930.png)![1779094752458](image/2026-05-18-004-fix-history-memo-editing-plan/1779094752458.png)---
title: Fix History Memo Editing
created: 2026-05-18
status: completed
type: fix
---

# Fix History Memo Editing Plan

## Problem Frame

Memo behavior is currently broken in two visible ways:

- In expanded history, pressing the pencil button does not appear to respond.
- Adding a memo for the current calculation does not show up after the calculation is saved, and opening history does not show the memo.

Existing unit tests cover some happy paths, but the real app behavior suggests the issue may be in UI command routing, touch handling inside the history row, or refresh/persistence after history entries are updated.

## Scope

Fix memo editing and display for:
- current calculation memo via `MEMO`,
- existing history-row note editing via pencil,
- note display inside expanded history,
- note persistence through `JsonHistoryRepository`.

Files likely to change:
- `src/ScientificCalculator.Mobile/MainPage.xaml`
- `src/ScientificCalculator.Mobile/ViewModels/MainViewModel.cs`
- `src/Calculator.Core/StandardCalculatorEngine.cs`
- `tests/ScientificCalculator.Mobile.Tests/ViewModels/MainViewModelTests.cs`
- `tests/ScientificCalculator.Mobile.Tests/Scenarios/MainViewModelScenarioTests.cs`
- possibly `tests/ScientificCalculator.Mobile.Tests\Services\JsonHistoryRepositoryRaceTests.cs` or a new repository persistence test

Do not change:
- memo button label or localized text unless needed for clarity,
- CSV export behavior from the previous plan,
- memory event history behavior,
- mini-history filtering rules.

## Current Code Signals

- `EditMemoCommand` sets `CurrentMemo`, and `Apply()` calls `calculator.SetNextHistoryNote(CurrentMemo)` before applying.
- `Apply()` clears `CurrentMemo` only when history count grows.
- `EditHistoryNoteCommand` calls `calculator.UpdateHistoryNote(entry, note)`, then `SaveHistory()` and `RefreshHistory(force: true)`.
- The expanded history row has both a row-level `TapGestureRecognizer` and child pencil/delete buttons inside a `SwipeView`.
- `HistoryEntryView` exposes `Note` and `HasNote` from the immutable `StandardHistoryEntry`; refresh must replace row view objects for note changes to appear.

## Key Decisions

1. Treat this as a behavioral bug, not just a styling issue.

Reason: the symptom includes both no reaction from pencil and memo not persisting/showing.

2. Verify both command paths independently.

Reason: “current calculation memo” and “edit existing history memo” share storage/display but use different commands and dialogs.

3. Keep the `MEMO` button attached only to calculation history entries.

Reason: memory-event entries are now recorded in full history. The main `MEMO` flow should not attach notes to `MR`/`M+`/`M-`/`MC`, but memory rows in expanded history should still be editable with the pencil button and exported through the existing `Note` CSV column.

## Result

- `MEMO` before `=` still stages a trimmed note for the next calculation.
- `MEMO` after a completed calculation now edits the latest calculation history note immediately.
- `MEMO` after a memory event skips the memory row and edits the latest calculation row.
- Expanded history pencil/delete commands are bound through `MainPage` command proxies so Android row taps do not swallow the visible pencil button.
- Memory history rows can be edited from expanded history with the pencil button; those notes remain part of normal history persistence and CSV export.

## Implementation Units

### U1: Reproduce And Strengthen ViewModel Tests

Files:
- `tests/ScientificCalculator.Mobile.Tests/ViewModels/MainViewModelTests.cs`
- `tests/ScientificCalculator.Mobile.Tests/Scenarios/MainViewModelScenarioTests.cs`

Change:
- Add/adjust tests for:
  - `MEMO` before `=` attaches the trimmed note to the saved calculation entry.
  - `CurrentMemo` clears after successful calculation save.
  - editing an existing history entry updates `ExpandedHistory[0].Note` and `HasNote`.
  - editing a note triggers repository save with the updated note.
  - memory-event entries do not steal the current memo intended for the next calculation.

Test scenarios:
- User taps `MEMO`, enters `"tax note"`, then calculates `5+5=`, expanded history shows note.
- User opens history and edits a saved row note from empty to `"memo"`, row shows note.
- User edits a saved row note to empty, row hides note.
- User sets current memo, presses `M+`, then completes a calculation; memo attaches to the calculation, not the memory event.

### U2: Fix Current Memo Attachment

Files:
- `src/ScientificCalculator.Mobile/ViewModels/MainViewModel.cs`
- `src/Calculator.Core/StandardCalculatorEngine.cs`

Change:
- Confirm `SetNextHistoryNote(CurrentMemo)` is applied only to calculation entries.
- Ensure new memory history entries do not consume or clear `nextHistoryNote`.
- Ensure `Apply()` only clears `CurrentMemo` when a calculation entry was added, not merely when a memory event previously changed history count.

Test scenarios:
- Current memo survives memory operations before calculation.
- Current memo clears after a successful calculation.
- Current memo does not clear after failed/incomplete calculation.

### U3: Fix Pencil Button Interaction

Files:
- `src/ScientificCalculator.Mobile/MainPage.xaml`

Change:
- Make the pencil button reliably receive taps inside the `SwipeView` row.
- If the row-level `TapGestureRecognizer` is swallowing child button taps on Android, move the row tap target to a non-button content area or use a dedicated tap region instead of attaching it to the whole `Border`.
- Keep delete button behavior intact.
- Keep swipe edit action if it works, but make the visible pencil button the primary reliable path.

Test scenarios:
- Tapping pencil opens the edit-note dialog.
- Tapping row body still uses the history entry.
- Tapping delete still deletes the row.
- Swiping to edit still works or is removed if redundant and unreliable.

### U4: Refresh And Persistence Check

Files:
- `src/ScientificCalculator.Mobile/ViewModels/MainViewModel.cs`
- `src/ScientificCalculator.Mobile/Services/JsonHistoryRepository.cs`
- tests as needed

Change:
- Ensure `RefreshHistory(force: true)` rebuilds `ExpandedHistory` after note edits.
- Ensure `SaveHistory()` saves updated notes and does not get canceled by immediate follow-up operations.
- If asynchronous debounced save is the issue, add a direct flush path for note edits or make repository save deterministic for explicit edits.

Test scenarios:
- Note edit appears immediately in `ExpandedHistory`.
- Reloading history from repository preserves the note.
- Rapid edit followed by app action does not lose the note.

### U5: Device Verification

Files:
- `scripts/agent-loop/Deploy-AndCapture.ps1`
- `docs/quality/ui-evidence/`

Change:
- Run app through the project SSOT script.
- Verify on emulator first, then install to phone only on request.

Manual scenarios:
- Add current memo, calculate, open history, confirm note visible.
- Tap pencil on the row, edit note, confirm changed text visible.
- Clear note through pencil, confirm note disappears.
- Try row tap and delete to ensure they still work.

## Verification

Run:
- targeted `MainViewModelTests`,
- targeted scenario tests,
- any repository persistence tests touched,
- app build/run through `Deploy-AndCapture.ps1`.

Then capture or manually inspect the expanded history screen after a note is added/edited.

## Risks

- Fixing the pencil tap by changing row gestures could accidentally break row tap-to-use. Keep separate tests/manual checks for both.
- Debounced repository saves may make tests pass but real app persistence flaky if the app closes quickly. Explicit note edits may need a stronger save path.
- Memory history entries added in the previous work may interact with “history count grew” logic. Tests should distinguish calculation entries from memory entries.

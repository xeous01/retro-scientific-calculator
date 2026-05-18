---
title: CSV Export Encoding, Memory Events, And LCD Status Cleanup
created: 2026-05-18
status: completed
type: fix
---

# CSV Export Encoding, Memory Events, And LCD Status Cleanup Plan

## Problem Frame

CSV export opens in Excel with calculator symbols corrupted. The screenshot shows expressions such as `36×36`, `69÷?`, and other scientific/operator characters becoming broken or replaced. The likely cause is that `HistoryExportService` writes UTF-8 text without a BOM, and Excel guesses a legacy local encoding instead of UTF-8.

The CSV `CreatedAt` column is also too precise for the user's spreadsheet workflow. It currently uses full round-trip timestamp precision with fractional seconds and offset. CSV export should show time only down to seconds.

The LCD status area should also be simplified further: remove the upper-right history/tools icons from the LCD because `HIST` and `SET` buttons already exist below. Use that freed position for `DEG` / `RAD`, with memory `M` directly beneath it.

Memory-key actions (`MR`, `M+`, `M-`, `MC`, and possibly existing `MS` internals) should not clutter the LCD mini history, but they should be visible in the expanded history and included in CSV export. This gives the user a complete audit trail without turning the tiny LCD preview into a log of every memory operation.

## Scope

Fix CSV export readability in common spreadsheet apps, record memory-key actions for expanded history/CSV, keep those memory events out of mini history, and clean up only the LCD status indicators.

Files likely to change:
- `src/ScientificCalculator.Mobile/Services/HistoryExportService.cs`
- `tests/ScientificCalculator.Mobile.Tests/Services/HistoryExportServiceTests.cs` or a new equivalent test file
- `src/Calculator.Core/StandardHistoryEntry.cs`
- `src/Calculator.Core/StandardCalculatorEngine.cs`
- `src/Calculator.Core/HistoryPreviewFormatter.cs`
- `tests/Calculator.Core.Tests/StandardCalculatorEngineMemoryTests.cs`
- `tests/Calculator.Core.Tests/HistoryPreviewFormatterTests.cs`
- `src/ScientificCalculator.Mobile/MainPage.xaml`
- possibly `docs/plans/2026-05-18-002-reverse-mini-history-display-plan.md` only if cross-referencing the completed LCD work is helpful

Do not change:
- calculator expression semantics
- history storage order
- CSV column names unless required for compatibility
- `HIST`, `SET`, or `MEMO` button behavior
- expanded history sheet layout

## Key Decisions

1. Write CSV as UTF-8 with BOM.

Reason: Excel on Windows reliably detects UTF-8 CSV when the BOM is present. This preserves `×`, `÷`, `−`, `√`, `π`, Korean notes, and formatted result text without replacing characters.

2. Keep real display symbols in CSV, not ASCII-normalized fallbacks.

Reason: the user wants exported history to match what the calculator showed. Converting `×` to `*` or `÷` to `/` would avoid encoding issues but would lose the user-visible record.

3. Keep normal CSV escaping.

Reason: expressions and notes may contain commas, quotes, or newlines. Continue quoting every field and escaping quotes as doubled quotes.

4. Format CSV `CreatedAt` to seconds precision.

Reason: spreadsheet review does not need fractional seconds. Use a stable, readable format such as `yyyy-MM-dd HH:mm:ss` so Excel displays it cleanly. Prefer local time to match the app's history display unless a later requirement asks for timezone-preserving export.

5. Remove LCD icon shortcuts and use the status corner for `DEG` over `M`.

Reason: `HIST` and `SET` already exist as visible buttons. Removing duplicate LCD icons gives mini-history more clean space and makes the remaining status indicators read like calculator state, not actions.

6. Record memory operations as history entries with a type/kind flag, not as ordinary calculation entries.

Reason: mini history and expanded history need different filtering. If memory events are just plain expression strings, every consumer has to guess from text. A small structured flag such as `Kind = Calculation | Memory` keeps filtering and CSV export explicit.

7. Keep memory events out of LCD mini history.

Reason: `MR`, `M+`, `M-`, and `MC` are useful in the full record but too noisy for a three-line LCD preview. Mini history should remain calculation-result focused.

8. Include memory events in expanded history and CSV.

Reason: the user wants the full history and exported file to show memory operations, so debugging or reviewing a calculation session does not lose context.

## Implementation Units

### U1: Add CSV Encoding Regression Coverage

Files:
- `tests/ScientificCalculator.Mobile.Tests/Services/HistoryExportServiceTests.cs`

Change:
- Add tests that export history containing `36×36`, `69÷3`, `5−2`, `√25`, `π`, and Korean note text.
- Assert the written file begins with the UTF-8 BOM bytes `EF BB BF`.
- Assert reading the file as UTF-8 preserves all symbols.
- Assert CSV escaping still handles commas, quotes, and notes.
- Assert `CreatedAt` exports only to second precision, with no fractional seconds.

Test scenarios:
- Symbol-heavy expression exports without corruption.
- Korean memo/note exports without corruption.
- Quote/comma fields remain valid CSV.
- Timestamp exports as `yyyy-MM-dd HH:mm:ss`.

### U2: Add Structured History Entry Kind For Memory Events

Files:
- `src/Calculator.Core/StandardHistoryEntry.cs`
- `src/Calculator.Core/StandardCalculatorEngine.cs`
- `tests/Calculator.Core.Tests/StandardCalculatorEngineMemoryTests.cs`

Change:
- Add a lightweight history-entry kind/category field with a default of `Calculation` to preserve existing serialized history compatibility.
- When `M+`, `M-`, `MR`, or `MC` succeeds, append a memory-event entry to normal history.
- Use clear user-facing expression/result text for memory events, for example:
  - `M+ 12` with result equal to the new memory value,
  - `M- 3` with result equal to the new memory value,
  - `MR` with result equal to recalled memory value,
  - `MC` with result empty or `0`, depending on display decision.
- Keep failed/no-op memory operations out of history if there is no meaningful state change.
- Preserve history limit behavior.

Test scenarios:
- `M+` creates a memory-kind history entry visible in `History`.
- `M-` creates a memory-kind history entry with the resulting memory value.
- `MR` creates a memory-kind history entry while still recalling the value into the expression.
- `MC` creates a memory-kind history entry when memory existed, then clears memory.
- Loading older saved history without a kind still treats entries as calculations.

### U3: Filter Memory Events Out Of Mini History

Files:
- `src/Calculator.Core/HistoryPreviewFormatter.cs`
- `tests/Calculator.Core.Tests/HistoryPreviewFormatterTests.cs`
- possibly `src/ScientificCalculator.Mobile/ViewModels/MainViewModel.cs`

Change:
- Update mini-history preview generation to include only calculation-kind entries.
- Keep expanded history collection unfiltered so memory events are still visible in the full sheet.

Test scenarios:
- Given history `[M+, calculation A, MR, calculation B]`, mini history shows only calculation A/B.
- Expanded history still contains memory entries in chronological order.
- Mini history ordering rule remains newest calculation at the bottom.

### U4: Write CSV With UTF-8 BOM And Include Memory Events

Files:
- `src/ScientificCalculator.Mobile/Services/HistoryExportService.cs`
- `tests/ScientificCalculator.Mobile.Tests/Services/HistoryExportServiceTests.cs`

Change:
- Replace default `File.WriteAllTextAsync(path, text, cancellationToken)` with an explicit UTF-8 encoding that emits a BOM.
- Keep the existing column order: `Expression,Result,Note,CreatedAt`.
- Include memory-event rows in CSV because `MainViewModel` already passes `calculator.History` to the exporter.
- Consider adding a `Kind` column only if the UI needs to distinguish memory rows in CSV. Default plan: avoid changing CSV columns for compatibility; encode memory action clearly in `Expression`.
- Replace `entry.CreatedAt.ToString("O")` with second-level formatting, preferably `entry.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss")`.
- Keep the existing `Escape` behavior unless tests expose a CSV escaping bug.

Test scenarios:
- U1 tests pass.
- Exported file still contains exactly four columns per row when opened as text.
- CSV includes rows for `M+`, `M-`, `MR`, and `MC` memory events.
- CSV preserves calculation and memory rows in the same order as expanded history.
- CSV `CreatedAt` values contain no fractional seconds and no long offset suffix.

### U5: Simplify LCD Status Corner

Files:
- `src/ScientificCalculator.Mobile/MainPage.xaml`

Change:
- Remove `Lcd_OpenTools` and `Lcd_OpenHistory` icon buttons from the LCD.
- Place `Lcd_AngleIndicator` (`DEG` / `RAD`) in the former top-right icon area.
- Place `LcdMemoryIndicator` (`M`) directly below `DEG` / `RAD`.
- Keep `M` hidden when no memory register exists.
- Keep mini-history right margin only as large as needed for the `DEG`/`M` status stack.

Test scenarios:
- LCD shows `DEG` / `RAD` at the top-right.
- LCD shows `M` under `DEG` only when memory exists.
- No history/tools icons remain in the LCD.
- `HIST` and `SET` buttons still provide those actions.
- Long mini-history expressions do not overlap the status stack.

### U6: Verification

Files:
- `scripts/agent-loop/Deploy-AndCapture.ps1`
- `docs/quality/ui-evidence/`

Change:
- Run targeted service tests and relevant view-model tests.
- Run the app through the project SSOT script.
- Capture the LCD in landscape with history and memory state visible.
- Manually inspect or script-read an exported CSV file to confirm the BOM and preserved symbols.

Test scenarios:
- `HistoryExportService` tests pass.
- App Debug build/install/launch succeeds through `Deploy-AndCapture.ps1`.
- Screenshot confirms top-right `DEG` and below it `M`, with no LCD history/settings icons.
- Exported CSV preserves `×`, `÷`, `−`, `√`, `π`, and Korean text when decoded as UTF-8.
- Exported CSV shows `CreatedAt` only to seconds.
- Expanded history shows memory operations.
- LCD mini history does not show memory operations.
- CSV includes memory operations.

## Risks

- Some non-Excel CSV consumers may expose the BOM as part of the first header if they do not handle UTF-8 BOM. This is usually acceptable for Windows/Excel compatibility and can be mitigated later with an explicit export format choice if needed.
- Removing LCD icon shortcuts removes a secondary access path. This is acceptable because `HIST` and `SET` remain visible as physical-style buttons.
- Too much right margin for the status stack could unnecessarily shorten mini-history text. Tune margin after screenshot verification.
- Adding memory events to the same history list can make history feel noisier. Mitigate by filtering them from mini history and using concise full-history row text.
- Adding a new `Kind` property may affect JSON persistence. Mitigate by giving it a default value and testing old entries deserialize as calculations.

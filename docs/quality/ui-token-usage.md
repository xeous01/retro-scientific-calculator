# UI Token Usage Matrix (MU0)

Generated: 2026-05-14
Scope: keys defined in `src/ScientificCalculator.Mobile/Resources/Themes/*.xaml`
Counts: occurrences of `(Dynamic|Static)Resource <Key>` in non-theme XAML/CS plus string-based `ResolveColor(...)` / `Resources[...]` in C#.

## Heavy-use keys (≥ 5 references)

| Key | Refs | Notes |
|---|---:|---|
| `PrimaryText` | 25 | Most-used color across pages |
| `ButtonTextLight` | 15 | All colored keys text |
| `ToolbarKey` / `PanelBackground` | 7 | Toolbar + panel chrome |
| `ScientificKey` | 6 | Sci+ panel |
| `PageBackground` / `SecondaryText` / `DangerText` | 5 | Page chrome, secondary, error |

## Medium-use keys (2–4 references)

`MutedText`(3), `AccentKey`(4), `HistoryDivider`(4), `PanelStroke`(4), `ButtonTextDark`(2), `DisplayText`(2).

## Light-use keys (1 reference)

Single-purpose brushes/colors used exactly once — typical for the carefully placed Casio chrome:
`CasioAccentKeyBrush`, `CasioDisplayFrame`, `CasioDisplayFrameStroke`, `CasioDisplayGlassBrush`, `CasioDisplayInnerStroke`, `CasioDisplayShadowBrush`, `CasioEqualKeyBrush`, `CasioFunctionKeyBrush`, `CasioHistoryScrim`, `CasioHistorySheetBrush`, `CasioHistorySheetFrame`, `CasioHistorySheetInnerStroke`, `CasioHistorySheetShadowBrush`, `CasioHistorySheetStroke`, `CasioInnerShellBrush`, `CasioInnerShellStroke`, `CasioKeyShadowBrush`, `CasioNumberKeyBrush`, `CasioOperatorKeyBrush`, `CasioOuterShadowBrush`, `CasioOuterShellBrush`, `CasioOuterShellStroke`, `CasioScientificKeyBrush`, `CasioToolbarKeyBrush`, `DisplayBackground`, `DisplayMutedText`, `HistoryRowBackground`, `KeyBackground`, `OperatorKey`.

C#-resolved (do not appear as DynamicResource) — via `ResolveColor("Key", ...)` in `GraphViewModel.cs`:
`GraphGridLine`, `GraphAxisLine`, `GraphAxisLabel`, `GraphLegendBackground`, `GraphLegendText`, `GraphSeries1..4`. All four series colors are read at runtime, so the keys are live even though raw grep shows 0 hits.

## Defined but unused — candidate for removal

These keys appear in `CasioGreen.xaml` (and parallel files) but never resolve to any UI element. Removing them shrinks dictionary cost and prevents drift between themes:

| Key | Status | Recommended action |
|---|---|---|
| `CasioDisplayShadow` (color) | Superseded by `CasioDisplayShadowBrush` | Remove from 4 theme files |
| `CasioHistorySheetShadow` (color) | Superseded by `CasioHistorySheetShadowBrush` | Remove from 4 theme files |
| `CasioOuterShadow` (color) | Superseded by `CasioOuterShadowBrush` | Remove from 4 theme files |
| `CasioKeyHighlightBrush` (brush) | No XAML/CS consumer | Keep — will be needed by MU2 key bevel (top highlight) |
| `DisplayDivider` (color) | LCD divider rendered inline | Keep — will be wired by MU1 LCD divider |
| `EqualKey` (color, flat) | Superseded by `CasioEqualKeyBrush` | Remove from 4 theme files |

Removal happens in MU2 (key reshuffle), not MU0 — MU0 records only.

## LCD font diagnosis

`MainPage.xaml` lines 107, 118, 135, 280, 323, 327, 333, 363 all use `FontFamily="monospace"` (Android system alias).

Search `git log --all -S "DSEG" -S "Segment" -S "Seven"` returns **zero commits**. A custom 7-segment font has never been committed to this repository. The "7-segment look" visible in `calc_history_use_final.png` (2026-05-10) was the Android system monospace at a smaller size, not DSEG. This is not a regression — MU1 introduces a custom LCD typeface for the first time.

## Action items captured here

1. MU0.3 adds `Dimensions.xaml` + `Typography.xaml` token dictionaries and registers `DSEG7Classic-Bold.ttf`.
2. MU1 wires `DisplayDivider` and the new `LcdResultFont` into `MainPage.xaml` LCD area.
3. MU2 prunes the 4 superseded-color keys above.

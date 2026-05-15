# Mini History 2-Line + DEG-Right Layout

Captured: 2026-05-15

## Changes

### Status strip — DEG moved to the right

`Lcd_StatusStrip` `ColumnDefinitions` flipped from `Auto,Auto,*,Auto` to `*,Auto,Auto,Auto`. The leading `*` pushes the `DEG / M / ☰` cluster to the right edge of the LCD, leaving the left half of the strip empty.

### Mini history capped to 2 lines

- `Dimensions.xaml` `MiniHistoryMaxLines` 3 → 2.
- `MainViewModel.MiniHistoryLineLimit` const 3 → 2, so `HistoryPreviewFormatter.BuildMiniPreview` only generates 2 lines worth of preview.

### Rendering fix — split into two labels

Earlier the mini history was a single `Label` with `Text` containing `\n`. On Android MAUI this was rendering at a clipped 15-pixel height (the `MaxLines=2` + `LineBreakMode=WordWrap` combination did not respect explicit newlines on this control). `uiautomator dump` confirmed the text was present in the tree but the bounding box height was 15px.

Fix:
- `MainViewModel` exposes `MiniHistoryLine1` and `MiniHistoryLine2` computed properties that split `MiniHistoryPreview` on `\n`.
- XAML replaces the single Label with a `VerticalStackLayout` containing two single-line Labels, each with explicit `HeightRequest="26"` to guarantee a visible band.

## Capture

| File | Notes |
|---|---|
| `height-fix.png` | After multiple calcs (last two: `7+7 = 14`, `3×4 = 12`). DEG is at the right next to ☰. Two history rows visible. Divider line + DSEG7 result `12`. |

## Known nit

At 18pt monospace on the LCD glass tone, the `+` and `×` glyphs can visually collide with adjacent digits at this density. Increasing the font slightly (or switching mini-history font to OpenSansSemibold) would resolve it; not done here because the user's primary ask was the layout, not the typography.

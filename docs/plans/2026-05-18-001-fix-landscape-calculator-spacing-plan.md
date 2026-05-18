---
title: Fix Landscape Calculator Spacing
created: 2026-05-18
status: completed
type: fix
---

# Fix Landscape Calculator Spacing Plan

## Problem Frame

In landscape scientific mode, the lower button line does not visually align between the left scientific panel and the right keypad. The LCD result digit, currently `0`, sits too close to the horizontal divider above it. The fix should make the LCD taller and use that added space to separate the result from the divider, while moving the left-panel buttons downward so the left and right panel bottoms align.

## Scope

Change only the main calculator layout and spacing in `src/ScientificCalculator.Mobile/MainPage.xaml`, with style-token extraction to `src/ScientificCalculator.Mobile/Resources/Styles/Dimensions.xaml` only if the numbers become repeated or theme-worthy.

Do not change calculator behavior, commands, key labels, history behavior, themes, or Android build scripts.

## Key Decisions

1. Treat landscape scientific mode as the primary target for this fix.
   The screenshot shows the issue when the left scientific block and right numeric keypad are side-by-side.

2. Increase the landscape LCD/display allocation first.
   `DisplayPanel` is currently fixed at `HeightRequest="202"` in landscape, and `CalculatorContent` uses `RowDefinitions="202,*"`. Increase this landscape row and panel height together so the shell remains coherent.

3. Use the extra LCD height inside `LcdContent`, not by shrinking text.
   The result should move away from the divider by increasing the result area/top breathing room and removing or reducing the upward `TranslationY="-2"` on `LcdResultLabel`.

4. Move the left scientific panel down to match the right keypad bottom line.
   `LandscapeScientificPanel` currently starts at the top with `HeightRequest="89"`, while `LandscapeKeypadGrid` gets pushed down by `Margin="0,96,0,0"` in scientific landscape mode. The plan should introduce matching vertical offset/placement for the left-side scientific buttons rather than changing button labels or row count.

## Implementation Units

### U1: Rebalance Landscape Display Height

Files:
- `src/ScientificCalculator.Mobile/MainPage.xaml`

Change:
- Adjust landscape `CalculatorContent` row definitions from the current `202,*` to a slightly taller first row.
- Keep `DisplayPanel HeightRequest` equal to that first row.
- Preserve portrait values unless portrait also visibly benefits after verification.

Test scenarios:
- In landscape scientific mode, the LCD panel is visibly taller than before.
- The right keypad still fits vertically without clipping the bottom row.
- The outer calculator shell still leaves a consistent bottom margin.

### U2: Add LCD Result Breathing Room

Files:
- `src/ScientificCalculator.Mobile/MainPage.xaml`

Change:
- Rebalance `LcdContent RowDefinitions`, currently `58,38,1,*`, so the divider stays stable while the result row gets more vertical breathing room.
- Remove or soften `LcdResultLabel TranslationY="-2"` so the result no longer rides upward toward the divider.
- Keep `MaxLines="1"` and tail truncation behavior intact.

Test scenarios:
- With display value `0`, the top of the digit has clear space below the divider.
- With a long result, text still truncates cleanly on one line.
- Mini history and expression rows remain readable and do not overlap status icons.

### U3: Lower Left Scientific Buttons In Landscape

Files:
- `src/ScientificCalculator.Mobile/MainPage.xaml`

Change:
- Add landscape scientific vertical offset to `LandscapeScientificPanel` or place it in a row/area that aligns its bottom with the visual bottom line of the adjacent keypad block.
- Keep the existing `42,42` row heights and `HeightRequest="89"` unless verification shows a small height adjustment is cleaner.
- Coordinate with the existing `LandscapeKeypadGrid Margin="0,96,0,0"` so both panels read as one aligned control surface.

Test scenarios:
- The bottom edge of the left scientific buttons visually aligns with the bottom edge of the right keypad’s bottom row.
- Left buttons do not collide with the LCD frame or shell border.
- Switching second mode still keeps labels centered inside the same button boxes.

### U4: Verify On Device/Emulator

Files:
- `scripts/agent-loop/Deploy-AndCapture.ps1`
- `docs/quality/ui-evidence/`

Change:
- Use only the project SSOT script for run/capture.
- Capture landscape scientific mode after the layout change.

Test scenarios:
- Run the app through `Deploy-AndCapture.ps1`, not direct `adb` or `dotnet publish`.
- Capture the corrected landscape screen.
- Confirm the three requested visual outcomes:
  1. left/right panel bottom lines align,
  2. result digit is farther from the LCD divider,
  3. the extra LCD height is used for spacing, not just empty shell growth.

## Risks

- Increasing the LCD height may squeeze the right keypad on shorter landscape screens.
- Moving the left scientific panel down may look right in scientific mode but odd if the same panel state is reused across other landscape widths.
- MAUI Android font metrics can make small vertical offsets look different on emulator and Galaxy, so final visual confirmation matters.

## Verification

Primary verification should be visual:
- landscape scientific mode screenshot,
- portrait sanity screenshot if the change touches shared LCD row definitions,
- quick tap check on `0`, `=`, and one scientific key to confirm hit targets still respond.

No core calculator unit tests are expected because this is layout-only.

# Programmer Landscape Split Layout Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Make Programmer landscape mode use a left/right split layout like the main calculator instead of compressing the portrait stack.

**Architecture:** Name the existing Programmer page sections and move them between two layout containers at runtime based on orientation. Portrait keeps the current vertical stack; landscape uses a two-column grid with display/mode/logic controls on the left and hex/numeric keypad on the right.

**Tech Stack:** .NET MAUI XAML, `OnSizeAllocated` responsive layout, existing `Deploy-AndCapture.ps1` emulator loop.

---

## Current Diagnosis

- `ProgrammerPage.xaml` is a single `ScrollView` with one `VerticalStackLayout`.
- In landscape it simply squeezes the same vertical stack into a short viewport, so only the top half of the keypad is visible.
- `ProgrammerPage.xaml.cs` has no responsive layout logic.
- The main calculator already treats landscape as a distinct layout. Programmer should do the same.

## Target User-Visible Layout

Portrait:
- Keep current layout:
  - title
  - display panel
  - base mode buttons
  - logic buttons
  - shift/hex row
  - number pad

Landscape:
- Full page uses two columns.
- Left column:
  - title
  - display panel
  - `BIN/OCT/DEC/HEX`
  - `AND/OR/XOR/NOT`
- Right column:
  - `<< >> A B C D E F`
  - number/action keypad
- Result: the main input keys should be visible without feeling like a cropped portrait page.

## Files

- Modify: `src/ScientificCalculator.Mobile/Pages/ProgrammerPage.xaml`
- Modify: `src/ScientificCalculator.Mobile/Pages/ProgrammerPage.xaml.cs`
- Verify: `docs/quality/ui-evidence/2026-05-18/`

## Task 1: Name Existing Layout Sections

- [ ] In `ProgrammerPage.xaml`, replace the outer `ScrollView` content with a named root grid:

```xml
<Grid x:Name="ProgrammerLayoutRoot" Padding="18" RowSpacing="10" ColumnSpacing="14">
    <VerticalStackLayout x:Name="ProgrammerPrimaryColumn" Spacing="12">
        ...
    </VerticalStackLayout>
    <VerticalStackLayout x:Name="ProgrammerKeypadColumn" Spacing="12" />
</Grid>
```

- [ ] Name these existing sections:
  - `ProgrammerTitleLabel`
  - `ProgrammerDisplayPanel`
  - `ProgrammerBaseGrid`
  - `ProgrammerLogicGrid`
  - `ProgrammerHexGrid`
  - `ProgrammerNumberGrid`

## Task 2: Preserve Portrait Layout

- [ ] In `ProgrammerPage.xaml.cs`, add `ApplyResponsiveLayout(width > height)`.
- [ ] In portrait:
  - one column, one row
  - `ProgrammerPrimaryColumn` contains all sections in original order
  - `ProgrammerKeypadColumn` is empty and hidden

Implementation shape:

```csharp
protected override void OnSizeAllocated(double width, double height)
{
    base.OnSizeAllocated(width, height);
    ApplyResponsiveLayout(width > height);
}

private void ApplyResponsiveLayout(bool isLandscape)
{
    if (isLandscape)
    {
        ApplyLandscapeLayout();
        return;
    }

    ApplyPortraitLayout();
}
```

## Task 3: Add Landscape Split Layout

- [ ] In landscape:
  - `ProgrammerLayoutRoot.ColumnDefinitions = 0.42*, 0.58*`
  - `ProgrammerPrimaryColumn` in column 0
  - `ProgrammerKeypadColumn` in column 1
  - left column children: title, display, base grid, logic grid
  - right column children: hex grid, number grid

Implementation helper pattern:

```csharp
private void MoveTo(Layout target, params View[] views)
{
    foreach (var view in views)
    {
        if (view.Parent is Layout current)
        {
            current.Children.Remove(view);
        }

        if (!target.Children.Contains(view))
        {
            target.Children.Add(view);
        }
    }
}
```

## Task 4: Landscape Sizing Tweaks

- [ ] Set landscape spacing slightly tighter:
  - primary column spacing: `8`
  - keypad column spacing: `8`
  - root padding: `12`
- [ ] Keep portrait spacing as current:
  - stack spacing: `12`
  - root padding: `18`
- [ ] Keep numeric row height at `48` initially. If capture still clips bottom rows badly, reduce only landscape number row heights to `44`.

## Task 5: Verify Key Behavior

- [ ] On emulator landscape, tap:
  - `HEX`
  - `A`
  - `F`
  - `7`
  - `0`
  - `AC`
- [ ] Confirm display changes and clears.

## Task 6: Verification Commands

- [ ] Run:

```powershell
dotnet test ScientificCalculator.sln --nologo
```

Expected:
- `Calculator.Core.Tests`: all pass
- `ScientificCalculator.Mobile.Tests`: all pass

- [ ] Run:

```powershell
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action run -Target emulator
```

Expected: Debug build/install/launch succeeds.

- [ ] Capture:

```powershell
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action capture -Target emulator -Label programmer-landscape-split-layout -Both
```

Expected: portrait remains readable; landscape shows left/right split and useful keypad rows without the old compressed portrait feel.

## Regression And Tradeoff Risks

| Risk | User-visible impact |
| --- | --- |
| Moving XAML views between containers can reorder or drop a section | A row such as `A-F` or number pad could disappear after rotation. |
| Reparenting views repeatedly on rotation can duplicate controls | Buttons could appear twice or spacing could grow after rotating several times. |
| Portrait layout could regress | The portrait screen that was just improved could lose its clean vertical order. |
| Landscape split may make display too narrow | Long binary values could truncate more aggressively in the left column. |
| Right keypad may still need scrolling on small landscape heights | Pixel 6 style landscape has limited height; a perfect no-scroll layout may require smaller keys. |
| Tap coordinates and command bindings could break if sections are reparented incorrectly | Buttons may look right but stop triggering commands. |
| Theme contrast could shift visually because sections move over a different perceived area | Existing theme resources should still apply, but screenshots must confirm. |

## Verification Matrix

| Risk | Verification |
| --- | --- |
| Section disappears after rotation | Capture portrait and landscape with `-Both`; inspect all six groups: title/display/base/logic/hex/number. |
| Duplicate controls after repeated rotation | Run `capture -Both` twice or rotate manually twice, then inspect no duplicate button rows. |
| Portrait order regresses | Portrait capture must match current improved portrait order. |
| Display too narrow | Enter `AF70` in HEX and inspect HEX/DEC/OCT/BIN rows in landscape. |
| Keypad still clipped | Landscape capture must show at least hex row and numeric/action rows in a usable right column; if bottom row still offscreen, reduce landscape row heights. |
| Commands break | Manually tap `HEX`, `A`, `F`, `7`, `0`, `AC` and confirm display updates/clears. |
| Theme contrast regresses | Check Casio Green visually; if time allows, sweep one light theme and one dark theme. |

## Acceptance Criteria

- Landscape no longer looks like a cropped portrait stack.
- Landscape has a clear left/right split similar in spirit to the main calculator.
- Portrait stays unchanged from the readable version.
- All programmer buttons remain readable.
- Key input behavior still works.
- Emulator portrait and landscape evidence is saved.
- No phone install unless explicitly requested.

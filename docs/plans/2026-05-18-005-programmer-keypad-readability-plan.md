# Programmer Keypad Readability Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Make the programmer/진수변환 keypad readable and button-like across all app skins.

**Architecture:** Reuse the existing calculator theme resources instead of inventing a separate programmer palette. Add programmer-specific button styles that map each key group to the same themed brush/text resources used by the main calculator, then verify every theme in portrait and landscape.

**Tech Stack:** .NET MAUI XAML, DynamicResource theme dictionaries, existing `Deploy-AndCapture.ps1` emulator loop, xUnit view-model tests only if behavior changes.

---

## Current Diagnosis

- `src/ScientificCalculator.Mobile/Pages/ProgrammerPage.xaml` uses plain `<Button ... />` without `Style`.
- Because of that, the keys appear as nearly transparent text on `PageBackground`; on Casio Green the white labels have poor contrast and the buttons have no visible surfaces.
- Existing theme resources already provide usable button colors:
  - Number keys: `CasioNumberKeyStyle`
  - Function keys: `CasioFunctionKeyStyle`
  - Scientific keys: `CasioScientificKeyStyle`
  - Operator/accent/equal keys: `CasioOperatorKeyStyle`, `CasioAccentKeyStyle`, `CasioEqualKeyStyle`
- The fix should not change programmer calculation behavior; this is primarily UI styling and responsive verification.

## Files

- Modify: `src/ScientificCalculator.Mobile/Pages/ProgrammerPage.xaml`
- Optional modify: `src/ScientificCalculator.Mobile/App.xaml`
- Verify: `docs/quality/ui-evidence/2026-05-18/`

## Task 1: Add Programmer-Specific Button Styles

- [ ] Add local styles to `ProgrammerPage.xaml` under `<ContentPage.Resources>`.

Recommended local styles:

```xml
<ContentPage.Resources>
    <Style x:Key="ProgrammerBaseModeButtonStyle" TargetType="Button" BasedOn="{StaticResource CasioToolbarKeyStyle}">
        <Setter Property="FontSize" Value="13" />
        <Setter Property="MinimumHeightRequest" Value="42" />
    </Style>

    <Style x:Key="ProgrammerLogicButtonStyle" TargetType="Button" BasedOn="{StaticResource CasioScientificKeyStyle}">
        <Setter Property="FontSize" Value="13" />
        <Setter Property="MinimumHeightRequest" Value="42" />
    </Style>

    <Style x:Key="ProgrammerHexButtonStyle" TargetType="Button" BasedOn="{StaticResource CasioFunctionKeyStyle}">
        <Setter Property="FontSize" Value="14" />
        <Setter Property="MinimumHeightRequest" Value="42" />
    </Style>

    <Style x:Key="ProgrammerNumberButtonStyle" TargetType="Button" BasedOn="{StaticResource CasioNumberKeyStyle}">
        <Setter Property="FontSize" Value="22" />
        <Setter Property="MinimumHeightRequest" Value="48" />
    </Style>

    <Style x:Key="ProgrammerActionButtonStyle" TargetType="Button" BasedOn="{StaticResource CasioAccentKeyStyle}">
        <Setter Property="FontSize" Value="16" />
        <Setter Property="MinimumHeightRequest" Value="48" />
    </Style>

    <Style x:Key="ProgrammerEqualButtonStyle" TargetType="Button" BasedOn="{StaticResource CasioEqualKeyStyle}">
        <Setter Property="FontSize" Value="22" />
    </Style>
</ContentPage.Resources>
```

## Task 2: Apply Styles By Key Type

- [ ] Base selector buttons `BIN/OCT/DEC/HEX`: use `ProgrammerBaseModeButtonStyle`.
- [ ] Logic buttons `AND/OR/XOR/NOT` and shifts `<<`/`>>`: use `ProgrammerLogicButtonStyle`.
- [ ] Hex digit buttons `A` through `F`: use `ProgrammerHexButtonStyle`.
- [ ] Number buttons `0` through `9`: use `ProgrammerNumberButtonStyle`.
- [ ] Backspace and `AC`: use `ProgrammerActionButtonStyle`.
- [ ] `=`: use `ProgrammerEqualButtonStyle`.

Example:

```xml
<Button
    AutomationId="Programmer_7"
    Grid.Row="0"
    Grid.Column="0"
    Text="7"
    Command="{Binding PressKeyCommand}"
    CommandParameter="7"
    Style="{StaticResource ProgrammerNumberButtonStyle}" />
```

## Task 3: Tighten Layout Without Breaking Tap Targets

- [ ] Keep the existing row structure, but make button rows visually solid.
- [ ] Ensure every row has at least 42-48 dp height.
- [ ] Avoid shrinking font below current 13 for compact function keys.
- [ ] Keep the display panel unchanged unless visual testing shows it collides with the new button height.

## Task 4: Theme Sweep

- [ ] Switch through all themes in Settings:
  - Casio Green
  - Pure Dark
  - Solar Light
  - Sepia
  - Sharp Aluminum
  - Engineer Workstation
- [ ] For each theme, open Programmer and confirm:
  - button surfaces are visible
  - text contrast is readable
  - disabled-looking keys are not accidentally styled as disabled
  - display labels `HEX/DEC/OCT/BIN` remain readable

## Task 5: Emulator Verification

- [ ] Run:

```powershell
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action run -Target emulator
```

Expected: Debug build/install/launch succeeds.

- [ ] Capture portrait and landscape on programmer page:

```powershell
.\scripts\agent-loop\Deploy-AndCapture.ps1 -Action capture -Target emulator -Label programmer-keypad-readability -Both
```

Expected: both images show visible button backgrounds and readable labels.

## Regression And Tradeoff Risks

| Risk | User-visible impact |
| --- | --- |
| Reusing main calculator styles may make programmer keys taller | The programmer page may need more scrolling, especially portrait mode. |
| Making `A-F` visible as function-style keys may imply they are always enabled | Users might expect hex digits to work in every base, even if base-specific behavior limits input. |
| Styling `=` with the orange equal key may visually dominate the page | It improves discoverability but may feel heavier than the compact tool-page UI. |
| Theme resource reuse could expose a weak contrast in one skin | A theme that works on the main calculator may still be weak on the programmer page background. |
| Changing button heights can shift landscape layout | Landscape may hide bottom rows or require scrolling if height grows too much. |
| This is a UI-only fix | It should not change key commands, but accidental XAML edits could break `CommandParameter` values. |

## Verification Matrix

| Risk | Verification |
| --- | --- |
| Key commands accidentally break | Manually enter `A`, `F`, `7`, `0`, `AND`, `AC`, `=` on emulator; confirm display updates/clears as before. |
| Portrait scrolling becomes worse | Portrait capture must show all important rows reachable; manually scroll if needed and confirm no row is clipped. |
| Landscape layout hides controls | `-Both` capture must show landscape has readable controls and bottom rows are accessible. |
| Theme contrast remains poor | Capture or inspect Programmer page under all six themes. |
| Button tap targets too small | Confirm compact rows remain at least 42 dp for function rows and 48 dp for number/action rows. |
| Existing settings/menu navigation regresses | Open Settings -> Programmer after theme changes; Android Back returns correctly. |

## Acceptance Criteria

- Programmer keys no longer appear as floating white text on background.
- Button surfaces and labels are readable in every skin.
- Base, logic, hex, number, action, and equal keys have distinct visual roles.
- Existing programmer input behavior is unchanged.
- Emulator portrait and landscape captures are saved.
- No phone install unless explicitly requested after implementation.

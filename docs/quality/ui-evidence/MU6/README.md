# MU6 Evidence — First-run Coachmark + History Sheet Polish

Captured: 2026-05-14 on `emulator-5554` (Pixel 6 Pro, API 35, x86_64)

## Coachmark (one-time)

- Overlay shown only when `Preferences("ui.coachmark.dismissed", false)` is false.
- 3 numbered hints + Got it button. Tap anywhere outside the panel or on Got it dismisses.
- Localized: `Coach_Title / Hint1..3 / GotIt` keys added to en + ko resx (5 each = 10 total).
- VM stays platform-agnostic via `MainViewModel.ConfigureCoachmark(initiallyVisible, onDismissed)` — the View (`MainPage.xaml.cs`) wires it to `Preferences.Default`.

## History sheet polish

- Added a 4×44dp rounded `BoxView` drag handle at the top of the sheet (`HistorySheet_DragHandle`) so users can see this is a sheet that can be flicked closed (visual affordance even though Shell doesn't bind the gesture by default).
- Grid `RowDefinitions` extended from `Auto,*` to `Auto,Auto,*` to host the handle row.

## Captures

| File | Notes |
|---|---|
| `main-coachmark.png` | Fresh install. Dim overlay (#CC000000) + centered Welcome panel + 3 hints + Got it. |
| `main-after-dismiss.png` | After tapping Got it. Coachmark gone. |
| `main-relaunch.png` | Force-stop + relaunch confirms persistence — coachmark stays dismissed. |

## Exit gate

- [x] Coachmark renders on first run with localized text
- [x] Dismiss persists across process restarts
- [x] Drag handle BoxView visible on history sheet
- [x] `dotnet test` 421/421
- [x] Android Release build 0 warning

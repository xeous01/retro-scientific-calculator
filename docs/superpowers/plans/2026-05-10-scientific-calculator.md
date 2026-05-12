# Scientific Calculator Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a premium Casio-style Windows WPF scientific calculator executable with tactile button animation and advanced calculator behavior.

**Architecture:** The solution uses a WPF app for the desktop interface and a separate calculator core library for expression evaluation, memory, angle mode, and history. Core behavior is covered by automated tests before the WPF shell consumes it.

**Tech Stack:** C# 12, .NET 9, WPF, xUnit tests.

---

## File Structure

- `ScientificCalculator.sln`: solution file
- `src/Calculator.Core/Calculator.Core.csproj`: testable calculator logic
- `src/Calculator.Core/CalculatorEngine.cs`: expression evaluation facade
- `src/Calculator.Core/ExpressionParser.cs`: recursive descent parser for arithmetic, functions, constants, powers, factorial, and parentheses
- `src/Calculator.Core/AngleMode.cs`: DEG/RAD enum
- `src/Calculator.Core/CalculatorResult.cs`: success/error result model
- `src/Calculator.Core/MemoryStore.cs`: MC/MR/M+/M-/MS behavior
- `src/Calculator.Core/HistoryStore.cs`: bounded calculation history
- `tests/Calculator.Core.Tests/CalculatorEngineTests.cs`: engine behavior tests
- `tests/Calculator.Core.Tests/MemoryStoreTests.cs`: memory behavior tests
- `src/ScientificCalculator.App/ScientificCalculator.App.csproj`: WPF executable
- `src/ScientificCalculator.App/MainWindow.xaml`: calculator layout
- `src/ScientificCalculator.App/MainWindow.xaml.cs`: input, command, animation, and engine integration
- `src/ScientificCalculator.App/App.xaml`: shared colors and button styles

## Tasks

### Task 1: Create Solution And Failing Core Tests

- [ ] Create solution, core library, WPF app, and test project.
- [ ] Add a core test that expects `1+2*3` to evaluate to `7`.
- [ ] Run the test and verify it fails because `CalculatorEngine` is not implemented.

Expected command:

```powershell
dotnet test
```

Expected result: failing test before production calculation code exists.

### Task 2: Implement Core Arithmetic

- [ ] Implement `CalculatorResult`, `AngleMode`, `CalculatorEngine`, and a minimal parser.
- [ ] Support `+`, `-`, `*`, `/`, parentheses, decimals, unary plus, and unary minus.
- [ ] Run tests and verify arithmetic passes.

### Task 3: Add Scientific Functions

- [ ] Add failing tests for `sin`, `cos`, `tan`, `asin`, `acos`, `atan`, `log`, `ln`, `sqrt`, `^`, factorial, `pi`, and `e`.
- [ ] Implement the parser branches for functions, constants, exponentiation, and postfix factorial.
- [ ] Verify all scientific function tests pass.

### Task 4: Add Memory And History

- [ ] Add failing tests for `MC`, `MR`, `MS`, `M+`, and `M-`.
- [ ] Implement `MemoryStore`.
- [ ] Add `HistoryStore` with newest-first bounded entries.
- [ ] Verify core tests pass.

### Task 5: Build Casio-Style WPF Layout

- [ ] Create the compact calculator body, LCD display, dense scientific keypad, and compact history panel.
- [ ] Use graphite, charcoal, muted steel, LCD green-gray, amber execute key, and red/orange delete accents.
- [ ] Keep all labels readable at the target desktop size.

### Task 6: Add Tactile Button Interaction

- [ ] Define a custom keycap style with raised state, hover state, pressed state, and disabled state.
- [ ] Use fast press/release visual movement so mouse and keyboard activation both feel physical.
- [ ] Map keyboard input to the same command path as button clicks.

### Task 7: Wire UI To Core

- [ ] Convert each button into expression tokens or commands.
- [ ] Evaluate on `=` and Enter.
- [ ] Show friendly errors without crashing.
- [ ] Restore expressions from history selections.

### Task 8: Verify Build And Manual Experience

- [ ] Run `dotnet test`.
- [ ] Run `dotnet build`.
- [ ] Launch the WPF app.
- [ ] Manually verify display readability, tactile button press, DEG/RAD behavior, memory behavior, history restore, and representative calculations.

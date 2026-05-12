# Scientific Calculator Design

## Goal

Build a Windows desktop scientific calculator as a C# WPF executable. The app should feel like a premium physical engineering calculator rather than a generic flat desktop form.

## Visual Direction

The calculator will use a Casio-inspired hardware aesthetic without copying any brand marks or exact product identity.

- Matte graphite and charcoal calculator body
- LCD-like top display with a muted green-gray glow
- Dense tactile button grid
- Distinct button families for numeric keys, operators, scientific functions, memory keys, and execute/delete actions
- One or two restrained accent colors for important keys such as equals, delete, shift, and mode
- Compact proportions, closer to a real scientific calculator than a wide dashboard

Buttons should look physically pressable. On pointer press, keyboard activation, or touch press, the key should move down slightly, reduce its shadow, darken or brighten subtly, and then spring back when released.

## Functional Scope

The first version will be an advanced scientific calculator.

Included:

- Basic arithmetic: addition, subtraction, multiplication, division
- Parentheses, decimal input, sign toggle
- Trigonometry: sin, cos, tan
- Inverse trigonometry: asin, acos, atan
- Logarithms: log10 and natural log
- Powers and roots: square, square root, arbitrary exponent
- Constants: pi and e
- Factorial
- DEG/RAD angle mode
- 2nd mode for alternate functions
- Memory functions: MC, MR, M+, M-, MS
- Calculation history with previous expression and result
- Basic keyboard support for numbers, operators, Enter, Escape, Backspace, and mapped scientific keys where practical

Out of scope for the first version:

- Graphing
- Unit conversion
- Programming-base modes such as binary, octal, and hexadecimal
- Symbolic algebra
- Matrix or complex-number workflows

## Architecture

The app will keep UI behavior separate from calculation behavior.

- `MainWindow`: WPF shell, display, button grid, history panel, input events
- `CalculatorEngine`: expression normalization, evaluation, error reporting
- `AngleMode`: DEG/RAD conversion behavior
- `MemoryStore`: calculator memory state and commands
- `HistoryStore`: recent calculation records
- `CalculatorKey`: metadata for labels, tokens, categories, and alternate 2nd-mode labels

The expression evaluator should use a reliable .NET math expression library if available. Calculator-specific behavior such as DEG/RAD conversion, factorial support, constants, and friendly display tokens will be wrapped by the application layer.

## UI Layout

The main window will have three zones.

1. Display zone

   Shows the current expression, result or error message, active angle mode, and 2nd/memory indicators.

2. Keypad zone

   Uses a dense grid inspired by a physical scientific calculator. Function keys occupy upper rows, numeric keys occupy lower rows, and operation keys are visually separated.

3. History zone

   A compact side or bottom panel shows recent calculations. It should not dominate the calculator body. Selecting a history item restores its expression.

## Button Interaction

Each key will use a custom WPF control style.

- Normal: raised keycap with subtle top highlight and lower shadow
- Hover: slightly brighter surface
- Pressed: vertical translation down by roughly 1 to 2 pixels, smaller shadow, stronger inner shade
- Disabled: reduced opacity and flatter appearance
- Keyboard-triggered press: same visual press animation as mouse/touch

The animation should be fast and tactile, around 60 to 100 ms, so the app feels responsive rather than decorative.

## Error Handling

Invalid calculations should not crash the app.

- Division by zero shows a short display error
- Syntax errors show a short display error
- Invalid function domains, such as sqrt of a negative number in real-number mode, show a short display error
- After an error, clear or overwrite should recover naturally

## Testing

Tests should cover the calculator logic separately from the WPF UI.

- Arithmetic precedence
- Parentheses
- DEG/RAD trigonometry
- Inverse trigonometry
- Logarithms and powers
- Factorial
- Memory operations
- Invalid expression handling

Manual verification should cover the WPF interaction details:

- Button press animation with mouse
- Button press animation with keyboard
- Display readability
- Dense layout fit at the target window size
- History restore behavior

## Acceptance Criteria

- The project builds as a Windows WPF desktop app.
- The app can be run as a normal Windows executable.
- The UI visibly matches the premium physical scientific calculator direction.
- Buttons visibly depress and rebound when clicked.
- Core advanced scientific calculations work correctly.
- Calculation errors are shown without crashing.
- Calculation history and memory functions work.

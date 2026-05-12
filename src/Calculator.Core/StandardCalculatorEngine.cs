using System.Globalization;

namespace Calculator.Core;

public sealed class StandardCalculatorEngine
{
    private const int HistoryLimit = 20;
    private readonly List<StandardHistoryEntry> history = [];
    private string currentExpression = string.Empty;
    private string currentEntry = "0";
    private string lastAnswer = "0";
    private string nextHistoryNote = string.Empty;
    private bool hasError;

    public string Display => hasError ? "Error" : currentEntry;

    public string Expression => currentExpression;

    public AngleMode AngleMode { get; private set; } = AngleMode.Degrees;

    public IReadOnlyList<StandardHistoryEntry> History => history;

    public void Press(string key)
    {
        if (key is "AC")
        {
            Clear();
            return;
        }

        if (key is "=" or "APPLY")
        {
            Apply();
            return;
        }

        if (hasError)
        {
            hasError = false;
            currentEntry = "0";
        }

        switch (key)
        {
            case "⌫":
                currentExpression = currentExpression.Length <= 1 ? string.Empty : currentExpression[..^1];
                break;
            case "+":
            case "−":
            case "-":
            case "×":
            case "*":
            case "÷":
            case "/":
            case "^":
                AppendOperator(NormalizeOperator(key));
                break;
            case "(":
            case ")":
            case ".":
            case "%":
            case "√":
            case "π":
                currentExpression += key;
                break;
            case "sin":
            case "cos":
            case "tan":
            case "log":
            case "ln":
                currentExpression += key + "(";
                break;
            case "x²":
                currentExpression += "^2";
                break;
            case "1/x":
                currentExpression = string.IsNullOrWhiteSpace(currentExpression)
                    ? "1/(" + currentEntry + ")"
                    : "1/(" + currentExpression + ")";
                break;
            case "!":
            case "e":
            case "ANS":
                currentExpression += key;
                break;
            default:
                if (key.Length == 1 && char.IsDigit(key[0]))
                {
                    currentExpression += key;
                }
                break;
        }
    }

    public void SetExpression(string expression)
    {
        currentExpression = expression.Trim();
        hasError = false;
    }

    public void ToggleAngleMode()
    {
        AngleMode = AngleMode == AngleMode.Degrees ? AngleMode.Radians : AngleMode.Degrees;
    }

    public void ClearHistory()
    {
        history.Clear();
    }

    public void LoadHistory(IEnumerable<StandardHistoryEntry> entries)
    {
        history.Clear();
        history.AddRange(entries.Take(HistoryLimit).Select(NormalizeHistoryEntry));
    }

    public void UseHistoryResult(StandardHistoryEntry entry)
    {
        currentExpression = entry.Expression;
        currentEntry = entry.Result;
        hasError = false;
    }

    public void UpdateHistoryNote(StandardHistoryEntry entry, string note)
    {
        var index = history.FindIndex(candidate =>
            candidate.CreatedAt == entry.CreatedAt
            && candidate.Expression == entry.Expression
            && candidate.Result == entry.Result);
        if (index < 0)
        {
            return;
        }

        history[index] = history[index] with { Note = note.Trim() };
    }

    public void SetNextHistoryNote(string note)
    {
        nextHistoryNote = note.Trim();
    }

    private void Apply()
    {
        if (string.IsNullOrWhiteSpace(currentExpression))
        {
            return;
        }

        try
        {
            var result = new ExpressionParser(currentExpression, AngleMode, lastAnswer).Parse();
            currentEntry = Format(result);
            lastAnswer = currentEntry;
            hasError = false;
            history.Insert(0, new StandardHistoryEntry(currentExpression, currentEntry, DateTimeOffset.Now, nextHistoryNote));
            nextHistoryNote = string.Empty;
            if (history.Count > HistoryLimit)
            {
                history.RemoveAt(history.Count - 1);
            }
        }
        catch (InvalidOperationException)
        {
            hasError = true;
            currentEntry = "Error";
        }
        catch (DivideByZeroException)
        {
            hasError = true;
            currentEntry = "Error";
        }
        catch (OverflowException)
        {
            hasError = true;
            currentEntry = "Error";
        }
    }

    private void Clear()
    {
        currentExpression = string.Empty;
        currentEntry = "0";
        hasError = false;
    }

    private void AppendOperator(string operation)
    {
        if (string.IsNullOrWhiteSpace(currentExpression) && currentEntry != "0")
        {
            currentExpression = currentEntry;
        }

        currentExpression = currentExpression.TrimEnd() + operation;
    }

    private static string NormalizeOperator(string key)
    {
        return key switch
        {
            "-" => "−",
            "*" => "×",
            "/" => "÷",
            _ => key
        };
    }

    private static StandardHistoryEntry NormalizeHistoryEntry(StandardHistoryEntry entry)
    {
        return entry.CreatedAt == default
            ? entry with { CreatedAt = DateTimeOffset.Now }
            : entry;
    }

    private static string Format(decimal value)
    {
        return value.ToString("G12", CultureInfo.InvariantCulture);
    }

    private sealed class ExpressionParser(string expression, AngleMode angleMode, string lastAnswer)
    {
        private int position;

        public decimal Parse()
        {
            var result = ParseAddSubtract();
            SkipWhiteSpace();
            if (position != expression.Length)
            {
                throw new InvalidOperationException("Unexpected token.");
            }

            return result;
        }

        private decimal ParseAddSubtract()
        {
            var value = ParseMultiplyDivide();
            while (true)
            {
                SkipWhiteSpace();
                if (Match('+'))
                {
                    value += ParseMultiplyDivide();
                }
                else if (Match('−') || Match('-'))
                {
                    value -= ParseMultiplyDivide();
                }
                else
                {
                    return value;
                }
            }
        }

        private decimal ParseMultiplyDivide()
        {
            var value = ParsePower();
            while (true)
            {
                SkipWhiteSpace();
                if (Match('×') || Match('*'))
                {
                    value *= ParsePower();
                }
                else if (IsImplicitMultiplicationStart())
                {
                    value *= ParsePower();
                }
                else if (Match('÷') || Match('/'))
                {
                    var divisor = ParsePower();
                    if (divisor == 0m)
                    {
                        throw new DivideByZeroException();
                    }

                    value /= divisor;
                }
                else
                {
                    return value;
                }
            }
        }

        private decimal ParsePower()
        {
            var value = ParseUnary();
            SkipWhiteSpace();
            if (Match('^'))
            {
                var exponent = ParsePower();
                value = (decimal)Math.Pow((double)value, (double)exponent);
            }

            return value;
        }

        private decimal ParseUnary()
        {
            SkipWhiteSpace();
            if (Match('+'))
            {
                return ParseUnary();
            }

            if (Match('−') || Match('-'))
            {
                return -ParseUnary();
            }

            if (Match('√'))
            {
                var value = ParseUnary();
                if (value < 0m)
                {
                    throw new InvalidOperationException("Square root requires a non-negative value.");
                }

                return (decimal)Math.Sqrt((double)value);
            }

            return ParsePercent();
        }

        private decimal ParsePercent()
        {
            var value = ParsePrimary();
            while (true)
            {
                SkipWhiteSpace();
                if (Match('%'))
                {
                    value /= 100m;
                }
                else if (Match('!'))
                {
                    value = Factorial(value);
                }
                else
                {
                    return value;
                }
            }
        }

        private decimal ParsePrimary()
        {
            SkipWhiteSpace();
            if (MatchIdentifier("ANS"))
            {
                return decimal.TryParse(lastAnswer, NumberStyles.Float, CultureInfo.InvariantCulture, out var answer)
                    ? answer
                    : throw new InvalidOperationException("Invalid answer.");
            }

            if (MatchIdentifier("sin"))
            {
                return ApplyTrig(Math.Sin, ParseFunctionArgument());
            }

            if (MatchIdentifier("cos"))
            {
                return ApplyTrig(Math.Cos, ParseFunctionArgument());
            }

            if (MatchIdentifier("tan"))
            {
                return ApplyTrig(Math.Tan, ParseFunctionArgument());
            }

            if (MatchIdentifier("log"))
            {
                var value = ParseFunctionArgument();
                if (value <= 0m)
                {
                    throw new InvalidOperationException("Logarithm requires a positive value.");
                }

                return (decimal)Math.Log10((double)value);
            }

            if (MatchIdentifier("ln"))
            {
                var value = ParseFunctionArgument();
                if (value <= 0m)
                {
                    throw new InvalidOperationException("Logarithm requires a positive value.");
                }

                return (decimal)Math.Log((double)value);
            }

            if (Match('e'))
            {
                return (decimal)Math.E;
            }

            if (Match('π'))
            {
                return (decimal)Math.PI;
            }

            if (Match('('))
            {
                var value = ParseAddSubtract();
                SkipWhiteSpace();
                if (!Match(')'))
                {
                    throw new InvalidOperationException("Missing closing parenthesis.");
                }

                return value;
            }

            return ParseNumber();
        }

        private decimal ParseNumber()
        {
            SkipWhiteSpace();
            var start = position;
            while (position < expression.Length && (char.IsDigit(expression[position]) || expression[position] == '.'))
            {
                position++;
            }

            if (start == position)
            {
                throw new InvalidOperationException("Number expected.");
            }

            var token = expression[start..position];
            return decimal.TryParse(token, NumberStyles.Number, CultureInfo.InvariantCulture, out var value)
                ? value
                : throw new InvalidOperationException("Invalid number.");
        }

        private decimal ParseFunctionArgument()
        {
            SkipWhiteSpace();
            if (!Match('('))
            {
                throw new InvalidOperationException("Function argument requires parentheses.");
            }

            var value = ParseAddSubtract();
            SkipWhiteSpace();
            if (!Match(')'))
            {
                throw new InvalidOperationException("Missing closing parenthesis.");
            }

            return value;
        }

        private decimal ApplyTrig(Func<double, double> function, decimal value)
        {
            var radians = angleMode == AngleMode.Degrees
                ? (double)value * Math.PI / 180d
                : (double)value;
            return (decimal)function(radians);
        }

        private static decimal Factorial(decimal value)
        {
            if (value < 0m || value != decimal.Truncate(value) || value > 27m)
            {
                throw new InvalidOperationException("Factorial requires a non-negative integer up to 27.");
            }

            var result = 1m;
            for (var i = 2; i <= (int)value; i++)
            {
                result *= i;
            }

            return result;
        }

        private bool Match(char expected)
        {
            if (position >= expression.Length || expression[position] != expected)
            {
                return false;
            }

            position++;
            return true;
        }

        private bool MatchIdentifier(string expected)
        {
            if (!expression[position..].StartsWith(expected, StringComparison.Ordinal))
            {
                return false;
            }

            position += expected.Length;
            return true;
        }

        private bool IsImplicitMultiplicationStart()
        {
            SkipWhiteSpace();
            return position < expression.Length
                && (expression[position] is '(' or '√' or 'π' or 'e'
                    || expression[position..].StartsWith("ANS", StringComparison.Ordinal)
                    || expression[position..].StartsWith("sin", StringComparison.Ordinal)
                    || expression[position..].StartsWith("cos", StringComparison.Ordinal)
                    || expression[position..].StartsWith("tan", StringComparison.Ordinal)
                    || expression[position..].StartsWith("log", StringComparison.Ordinal)
                    || expression[position..].StartsWith("ln", StringComparison.Ordinal));
        }

        private void SkipWhiteSpace()
        {
            while (position < expression.Length && char.IsWhiteSpace(expression[position]))
            {
                position++;
            }
        }
    }
}

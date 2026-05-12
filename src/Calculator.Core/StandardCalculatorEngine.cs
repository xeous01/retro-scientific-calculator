using System.Globalization;

namespace Calculator.Core;

public sealed class StandardCalculatorEngine
{
    private const int HistoryLimit = 20;
    private readonly List<StandardHistoryEntry> history = [];
    private string currentExpression = string.Empty;
    private string currentEntry = "0";
    private bool hasError;

    public string Display => hasError ? "Error" : currentEntry;

    public string Expression => currentExpression;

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

    private void Apply()
    {
        if (string.IsNullOrWhiteSpace(currentExpression))
        {
            return;
        }

        try
        {
            var result = new ExpressionParser(currentExpression).Parse();
            currentEntry = Format(result);
            hasError = false;
            history.Insert(0, new StandardHistoryEntry(currentExpression, currentEntry, DateTimeOffset.Now));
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

    private sealed class ExpressionParser(string expression)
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
                if (!Match('%'))
                {
                    return value;
                }

                value /= 100m;
            }
        }

        private decimal ParsePrimary()
        {
            SkipWhiteSpace();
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

        private bool Match(char expected)
        {
            if (position >= expression.Length || expression[position] != expected)
            {
                return false;
            }

            position++;
            return true;
        }

        private bool IsImplicitMultiplicationStart()
        {
            SkipWhiteSpace();
            return position < expression.Length && expression[position] is '(' or '√';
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

using System.Globalization;

namespace Calculator.Core;

public enum CalculatorErrorKind
{
    None,
    DivideByZero,
    Overflow,
    DomainError
}

public sealed class StandardCalculatorEngine
{
    private const int HistoryLimit = 50_000;
    private readonly List<StandardHistoryEntry> history = [];
    private readonly MemoryStore memory = new();
    private string currentExpression = string.Empty;
    private string currentEntry = "0";
    private string lastAnswer = "0";
    private string nextHistoryNote = string.Empty;
    private bool hasError;

    public string Display => hasError ? "Error" : currentEntry;

    public CalculatorErrorKind LastError { get; private set; } = CalculatorErrorKind.None;

    public string Expression => currentExpression;

    public AngleMode AngleMode { get; private set; } = AngleMode.Degrees;

    public IReadOnlyList<StandardHistoryEntry> History => history;

    public bool HasMemoryRegister => memory.HasValue;

    public decimal MemoryValue => memory.RecallDecimal();

    public string MemoryDisplay => FormatMemoryValue();

    public void RestoreMemoryRegister(decimal value)
    {
        memory.Save(value);
    }

    public void RestoreMemoryRegister(string valueText)
    {
        if (decimal.TryParse(valueText, NumberStyles.Float, CultureInfo.InvariantCulture, out var decimalValue))
        {
            RestoreMemoryRegister(decimalValue);
            return;
        }

        if (double.TryParse(valueText, NumberStyles.Float, CultureInfo.InvariantCulture, out var approximateValue))
        {
            memory.SaveApproximate(approximateValue);
        }
    }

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

        if (key is "MR" or "MS" or "M+" or "M-" or "MC")
        {
            HandleMemory(key);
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
            case "asin":
            case "acos":
            case "atan":
            case "sinh":
            case "cosh":
            case "tanh":
            case "asinh":
            case "acosh":
            case "atanh":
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

    public bool TryPreviewExpression(string expression, out string result)
    {
        result = string.Empty;
        if (string.IsNullOrWhiteSpace(expression))
        {
            return false;
        }

        if (RequiresApproximateLastAnswer(expression) && TryEvaluateApproximate(expression, out result))
        {
            return true;
        }

        try
        {
            result = Format(new ExpressionEvaluator(ParseLastAnswer()).Evaluate(expression.Trim(), angleMode: AngleMode));
            return true;
        }
        catch (InvalidOperationException)
        {
            return TryEvaluateApproximate(expression, out result);
        }
        catch (DivideByZeroException)
        {
            return false;
        }
        catch (OverflowException)
        {
            return TryEvaluateApproximate(expression, out result);
        }
    }

    public void ToggleAngleMode()
    {
        AngleMode = AngleMode switch
        {
            AngleMode.Degrees => AngleMode.Radians,
            AngleMode.Radians => AngleMode.Gradians,
            _ => AngleMode.Degrees
        };
    }

    public void ClearHistory()
    {
        history.Clear();
    }

    public bool DeleteHistoryEntry(StandardHistoryEntry entry)
    {
        var index = FindHistoryEntryIndex(entry);
        if (index < 0)
        {
            return false;
        }

        history.RemoveAt(index);
        return true;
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
        var index = FindHistoryEntryIndex(entry);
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

        if (RequiresApproximateLastAnswer(currentExpression) && TryApplyApproximate())
        {
            return;
        }

        try
        {
            var result = new ExpressionEvaluator(ParseLastAnswer()).Evaluate(currentExpression, angleMode: AngleMode);
            currentEntry = Format(result);
            lastAnswer = currentEntry;
            hasError = false;
            LastError = CalculatorErrorKind.None;
            AddHistoryEntry(new StandardHistoryEntry(currentExpression, currentEntry, DateTimeOffset.Now, nextHistoryNote));
            nextHistoryNote = string.Empty;
        }
        catch (InvalidOperationException)
        {
            if (TryApplyApproximate())
            {
                return;
            }

            hasError = true;
            currentEntry = "Error";
            LastError = CalculatorErrorKind.DomainError;
        }
        catch (DivideByZeroException)
        {
            hasError = true;
            currentEntry = "Error";
            LastError = CalculatorErrorKind.DivideByZero;
        }
        catch (OverflowException)
        {
            if (TryApplyApproximate())
            {
                return;
            }

            hasError = true;
            currentEntry = "Error";
            LastError = CalculatorErrorKind.Overflow;
        }
    }

    private void Clear()
    {
        currentExpression = string.Empty;
        currentEntry = "0";
        hasError = false;
    }

    private void HandleMemory(string key)
    {
        if (key == "MC")
        {
            if (memory.HasValue)
            {
                AddMemoryHistoryEntry("MC", "0");
            }

            memory.Clear();
            return;
        }

        if (key == "MR")
        {
            if (hasError)
            {
                hasError = false;
                currentEntry = "0";
            }

            currentExpression += memory.IsApproximate
                ? FormatScientific(memory.Recall())
                : memory.RecallDecimal().ToString("G12", CultureInfo.InvariantCulture);
            AddMemoryHistoryEntry("MR", MemoryDisplay);
            return;
        }

        if (!TryGetOperandValue(out var operand))
        {
            return;
        }

        switch (key)
        {
            case "MS":
                SaveMemoryOperand(operand);
                AddMemoryHistoryEntry($"MS {FormatOperand(operand)}", MemoryDisplay);
                break;
            case "M+":
                AddMemoryOperand(operand);
                AddMemoryHistoryEntry($"M+ {FormatOperand(operand)}", MemoryDisplay);
                break;
            case "M-":
                SubtractMemoryOperand(operand);
                AddMemoryHistoryEntry($"M- {FormatOperand(operand)}", MemoryDisplay);
                break;
        }
    }

    private void AddMemoryHistoryEntry(string expression, string result)
    {
        AddHistoryEntry(new StandardHistoryEntry(
            expression,
            result,
            DateTimeOffset.Now,
            Kind: StandardHistoryEntryKind.Memory));
    }

    private void AddHistoryEntry(StandardHistoryEntry entry)
    {
        history.Insert(0, entry);
        if (history.Count > HistoryLimit)
        {
            history.RemoveAt(history.Count - 1);
        }
    }

    private bool TryGetOperandValue(out MemoryOperand value)
    {
        value = default;
        if (!string.IsNullOrWhiteSpace(currentExpression))
        {
            var evaluated = new ExpressionEvaluator(ParseLastAnswer()).TryEvaluate(currentExpression, angleMode: AngleMode);
            if (evaluated.HasValue)
            {
                value = MemoryOperand.FromDecimal(evaluated.Value);
                return true;
            }

            if (TryEvaluateApproximateValue(currentExpression, out var approximate))
            {
                value = MemoryOperand.FromApproximate(approximate);
                return true;
            }
        }

        if (decimal.TryParse(lastAnswer, NumberStyles.Float, CultureInfo.InvariantCulture, out var decimalValue))
        {
            value = MemoryOperand.FromDecimal(decimalValue);
            return true;
        }

        if (double.TryParse(lastAnswer, NumberStyles.Float, CultureInfo.InvariantCulture, out var approximateValue))
        {
            value = MemoryOperand.FromApproximate(approximateValue);
            return true;
        }

        return false;
    }

    private void SaveMemoryOperand(MemoryOperand operand)
    {
        if (operand.IsApproximate)
        {
            memory.SaveApproximate(operand.ApproximateValue);
            return;
        }

        memory.Save(operand.DecimalValue);
    }

    private void AddMemoryOperand(MemoryOperand operand)
    {
        if (operand.IsApproximate)
        {
            memory.AddApproximate(operand.ApproximateValue);
            return;
        }

        memory.Add(operand.DecimalValue);
    }

    private void SubtractMemoryOperand(MemoryOperand operand)
    {
        if (operand.IsApproximate)
        {
            memory.SubtractApproximate(operand.ApproximateValue);
            return;
        }

        memory.Subtract(operand.DecimalValue);
    }

    private string FormatOperand(MemoryOperand operand)
        => operand.IsApproximate
            ? FormatScientific(operand.ApproximateValue)
            : Format(operand.DecimalValue);

    private string FormatMemoryValue()
        => memory.IsApproximate
            ? FormatScientific(memory.Recall())
            : Format(memory.RecallDecimal());

    private bool TryEvaluateApproximateValue(string expression, out double value)
    {
        value = 0d;
        try
        {
            value = new ApproximateExpressionEvaluator(ParseLastAnswerApproximate()).Evaluate(expression.Trim(), AngleMode);
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
        catch (DivideByZeroException)
        {
            return false;
        }
        catch (OverflowException)
        {
            return false;
        }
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

    private int FindHistoryEntryIndex(StandardHistoryEntry entry)
    {
        return history.FindIndex(candidate =>
            candidate.CreatedAt == entry.CreatedAt
            && candidate.Expression == entry.Expression
            && candidate.Result == entry.Result);
    }

    private static string Format(decimal value)
    {
        var nearestInteger = Math.Round(value, 0, MidpointRounding.AwayFromZero);
        if (Math.Abs(value - nearestInteger) <= 0.000000000001m)
        {
            return nearestInteger.ToString("0", CultureInfo.InvariantCulture);
        }

        var text = value.ToString("0.############################", CultureInfo.InvariantCulture);
        return text.Contains('.', StringComparison.Ordinal)
            ? text.TrimEnd('0').TrimEnd('.')
            : text;
    }

    private bool TryApplyApproximate()
    {
        if (!TryEvaluateApproximate(currentExpression, out var result))
        {
            return false;
        }

        currentEntry = result;
        lastAnswer = currentEntry;
        hasError = false;
        LastError = CalculatorErrorKind.None;
        AddHistoryEntry(new StandardHistoryEntry(currentExpression, currentEntry, DateTimeOffset.Now, nextHistoryNote));
        nextHistoryNote = string.Empty;
        return true;
    }

    private bool TryEvaluateApproximate(string expression, out string result)
    {
        result = string.Empty;
        try
        {
            var value = new ApproximateExpressionEvaluator(ParseLastAnswerApproximate()).Evaluate(expression.Trim(), AngleMode);
            result = FormatScientific(value);
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
        catch (DivideByZeroException)
        {
            return false;
        }
        catch (OverflowException)
        {
            return false;
        }
    }

    private bool RequiresApproximateLastAnswer(string expression)
    {
        return expression.Contains("ANS", StringComparison.OrdinalIgnoreCase)
            && !decimal.TryParse(lastAnswer, NumberStyles.Float, CultureInfo.InvariantCulture, out _)
            && double.TryParse(lastAnswer, NumberStyles.Float, CultureInfo.InvariantCulture, out _);
    }

    private double ParseLastAnswerApproximate()
    {
        return double.TryParse(lastAnswer, NumberStyles.Float, CultureInfo.InvariantCulture, out var answer)
            ? answer
            : 0d;
    }

    private static string FormatScientific(double value)
    {
        var text = value.ToString("0.###############E+0", CultureInfo.InvariantCulture);
        return text.Replace("E+", "E+", StringComparison.Ordinal);
    }

    private decimal ParseLastAnswer()
    {
        return decimal.TryParse(lastAnswer, NumberStyles.Float, CultureInfo.InvariantCulture, out var answer)
            ? answer
            : 0m;
    }

    private readonly record struct MemoryOperand(
        bool IsApproximate,
        decimal DecimalValue,
        double ApproximateValue)
    {
        public static MemoryOperand FromDecimal(decimal value)
            => new(false, value, 0d);

        public static MemoryOperand FromApproximate(double value)
            => new(true, 0m, value);
    }
}

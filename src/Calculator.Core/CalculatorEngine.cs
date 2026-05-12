namespace Calculator.Core;

public sealed class CalculatorEngine
{
    public CalculatorResult Evaluate(string expression, AngleMode angleMode = AngleMode.Radians)
    {
        if (string.IsNullOrWhiteSpace(expression))
        {
            return CalculatorResult.Error("Expression is empty");
        }

        try
        {
            var normalized = expression
                .Replace("×", "*", StringComparison.Ordinal)
                .Replace("÷", "/", StringComparison.Ordinal)
                .Replace("−", "-", StringComparison.Ordinal)
                .Replace("π", "pi", StringComparison.OrdinalIgnoreCase)
                .Replace("√", "sqrt", StringComparison.OrdinalIgnoreCase);

            var parser = new ExpressionParser(normalized, angleMode);
            var value = parser.Parse();

            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                return CalculatorResult.Error("Invalid calculation");
            }

            return CalculatorResult.Success(value);
        }
        catch (CalculatorParseException ex)
        {
            return CalculatorResult.Error(ex.Message);
        }
        catch (OverflowException)
        {
            return CalculatorResult.Error("Value is too large");
        }
    }
}

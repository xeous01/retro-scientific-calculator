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
            var value = new ExpressionEvaluator().Evaluate(expression, angleMode: angleMode);
            return CalculatorResult.Success((double)value);
        }
        catch (InvalidOperationException ex)
        {
            return CalculatorResult.Error(ex.Message);
        }
        catch (DivideByZeroException)
        {
            return CalculatorResult.Error("Cannot divide by zero");
        }
        catch (OverflowException)
        {
            return CalculatorResult.Error("Value is too large");
        }
    }
}

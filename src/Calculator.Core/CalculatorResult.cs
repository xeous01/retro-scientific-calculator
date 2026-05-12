namespace Calculator.Core;

public sealed record CalculatorResult(bool IsSuccess, double Value, string? ErrorMessage)
{
    public static CalculatorResult Success(double value) => new(true, value, null);

    public static CalculatorResult Error(string message) => new(false, 0, message);
}

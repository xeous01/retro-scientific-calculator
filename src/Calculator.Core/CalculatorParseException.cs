namespace Calculator.Core;

public sealed class CalculatorParseException : Exception
{
    public CalculatorParseException(string message) : base(message)
    {
    }
}

namespace Calculator.Core;

public interface IExpressionEvaluator
{
    decimal Evaluate(string expression, IReadOnlyDictionary<string, decimal>? variables = null, AngleMode angleMode = AngleMode.Degrees);

    decimal? TryEvaluate(string expression, IReadOnlyDictionary<string, decimal>? variables = null, AngleMode angleMode = AngleMode.Degrees);
}

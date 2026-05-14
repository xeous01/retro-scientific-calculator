using Calculator.Core;

namespace Calculator.Core.Tests;

public sealed class ExpressionParserFuzzTests
{
    [Fact]
    public void TryEvaluate_DoesNotCrashForGeneratedExpressions()
    {
        var evaluator = new ExpressionEvaluator();
        var random = new Random(20260514);

        for (var index = 0; index < 1000; index++)
        {
            var expression = BuildExpression(random, depth: 0);
            var exception = Record.Exception(() => evaluator.TryEvaluate(expression));

            Assert.Null(exception);
        }
    }

    private static string BuildExpression(Random random, int depth)
    {
        if (depth >= 3)
        {
            return random.Next(-20, 21).ToString();
        }

        return random.Next(8) switch
        {
            0 => $"({BuildExpression(random, depth + 1)}+{BuildExpression(random, depth + 1)})",
            1 => $"({BuildExpression(random, depth + 1)}-{BuildExpression(random, depth + 1)})",
            2 => $"({BuildExpression(random, depth + 1)}*{BuildExpression(random, depth + 1)})",
            3 => $"({BuildExpression(random, depth + 1)}/{NonZero(random)})",
            4 => $"sin({random.Next(-360, 361)})",
            5 => $"cos({random.Next(-360, 361)})",
            6 => $"√({random.Next(0, 100)})",
            _ => random.Next(-100, 101).ToString()
        };
    }

    private static int NonZero(Random random)
    {
        var value = random.Next(-20, 21);
        return value == 0 ? 1 : value;
    }
}

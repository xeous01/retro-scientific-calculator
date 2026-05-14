using System.Globalization;

namespace Calculator.Core;

public sealed class ExpressionEvaluator(decimal lastAnswer = 0m) : IExpressionEvaluator
{
    public decimal Evaluate(string expression, IReadOnlyDictionary<string, decimal>? variables = null, AngleMode angleMode = AngleMode.Degrees)
    {
        return new Parser(expression, angleMode, variables ?? new Dictionary<string, decimal>(), lastAnswer).Parse();
    }

    public decimal? TryEvaluate(string expression, IReadOnlyDictionary<string, decimal>? variables = null, AngleMode angleMode = AngleMode.Degrees)
    {
        try
        {
            var value = Evaluate(expression, variables, angleMode);
            return value;
        }
        catch (DivideByZeroException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
        catch (OverflowException)
        {
            return null;
        }
    }

    private sealed class Parser(
        string expression,
        AngleMode angleMode,
        IReadOnlyDictionary<string, decimal> variables,
        decimal lastAnswer)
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
                value = EnsureFinite((decimal)Math.Pow((double)value, (double)ParsePower()));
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
                return SquareRoot(ParseUnary());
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
                return lastAnswer;
            }

            var function = MatchFunctionName();
            if (function is not null)
            {
                return EvaluateFunction(function, ParseFunctionArgument());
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

            if (position < expression.Length && char.IsLetter(expression[position]))
            {
                var name = ParseIdentifier();
                if (string.Equals(name, "pi", StringComparison.OrdinalIgnoreCase))
                {
                    return (decimal)Math.PI;
                }

                return variables.TryGetValue(name, out var value)
                    ? value
                    : throw new InvalidOperationException($"Unknown variable '{name}'.");
            }

            return ParseNumber();
        }

        private string? MatchFunctionName()
        {
            foreach (var name in new[]
            {
                "asinh", "acosh", "atanh", "asin", "acos", "atan",
                "sinh", "cosh", "tanh", "sin", "cos", "tan",
                "sqrt", "log", "ln", "exp"
            })
            {
                if (MatchIdentifier(name))
                {
                    return name;
                }
            }

            return null;
        }

        private decimal EvaluateFunction(string name, decimal argument)
        {
            return name.ToLowerInvariant() switch
            {
                "asinh" => ExpandedScientificFunctions.Asinh(argument),
                "acosh" => ExpandedScientificFunctions.Acosh(argument),
                "atanh" => ExpandedScientificFunctions.Atanh(argument),
                "asin" => ExpandedScientificFunctions.Asin(argument, angleMode),
                "acos" => ExpandedScientificFunctions.Acos(argument, angleMode),
                "atan" => ExpandedScientificFunctions.Atan(argument, angleMode),
                "sinh" => ExpandedScientificFunctions.Sinh(argument),
                "cosh" => ExpandedScientificFunctions.Cosh(argument),
                "tanh" => ExpandedScientificFunctions.Tanh(argument),
                "sin" => HighPrecisionTrig.Sin(argument, angleMode),
                "cos" => HighPrecisionTrig.Cos(argument, angleMode),
                "tan" => HighPrecisionTrig.Tan(argument, angleMode),
                "sqrt" => SquareRoot(argument),
                "log" => argument > 0m ? EnsureFinite((decimal)Math.Log10((double)argument)) : throw new InvalidOperationException("Logarithm requires a positive value."),
                "ln" => argument > 0m ? EnsureFinite((decimal)Math.Log((double)argument)) : throw new InvalidOperationException("Logarithm requires a positive value."),
                "exp" => EnsureFinite((decimal)Math.Exp((double)argument)),
                _ => throw new InvalidOperationException($"Unknown function '{name}'.")
            };
        }

        private decimal ParseNumber()
        {
            SkipWhiteSpace();
            var start = position;
            while (position < expression.Length && (char.IsDigit(expression[position]) || expression[position] == '.'))
            {
                position++;
            }

            if (position < expression.Length && expression[position] is 'e' or 'E')
            {
                position++;
                if (position < expression.Length && expression[position] is '+' or '-')
                {
                    position++;
                }

                while (position < expression.Length && char.IsDigit(expression[position]))
                {
                    position++;
                }
            }

            if (start == position)
            {
                throw new InvalidOperationException("Number expected.");
            }

            var token = expression[start..position];
            return decimal.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
                ? value
                : throw new InvalidOperationException("Invalid number.");
        }

        private string ParseIdentifier()
        {
            var start = position;
            while (position < expression.Length && (char.IsLetterOrDigit(expression[position]) || expression[position] == '_'))
            {
                position++;
            }

            return expression[start..position];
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

        private static decimal SquareRoot(decimal value)
        {
            if (value < 0m)
            {
                throw new InvalidOperationException("Square root requires a non-negative value.");
            }

            return EnsureFinite((decimal)Math.Sqrt((double)value));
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
            SkipWhiteSpace();
            if (position >= expression.Length || expression[position] != expected)
            {
                return false;
            }

            position++;
            return true;
        }

        private bool MatchIdentifier(string expected)
        {
            SkipWhiteSpace();
            if (!expression[position..].StartsWith(expected, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var end = position + expected.Length;
            if (end < expression.Length && (char.IsLetterOrDigit(expression[end]) || expression[end] == '_'))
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
                    || char.IsLetter(expression[position]));
        }

        private void SkipWhiteSpace()
        {
            while (position < expression.Length && char.IsWhiteSpace(expression[position]))
            {
                position++;
            }
        }

        private static decimal EnsureFinite(decimal value)
        {
            return value;
        }
    }
}

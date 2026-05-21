using System.Globalization;

namespace Calculator.Core;

public sealed class ApproximateExpressionEvaluator(double lastAnswer = 0d)
{
    public double Evaluate(string expression, AngleMode angleMode = AngleMode.Degrees)
    {
        return new Parser(expression, angleMode, lastAnswer).Parse();
    }

    private sealed class Parser(string expression, AngleMode angleMode, double lastAnswer)
    {
        private int position;

        public double Parse()
        {
            var result = ParseAddSubtract();
            SkipWhiteSpace();
            if (position != expression.Length)
            {
                throw new InvalidOperationException("Unexpected token.");
            }

            return EnsureFinite(result);
        }

        private double ParseAddSubtract()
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
                    return EnsureFinite(value);
                }
            }
        }

        private double ParseMultiplyDivide()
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
                    if (divisor == 0d)
                    {
                        throw new DivideByZeroException();
                    }

                    value /= divisor;
                }
                else
                {
                    return EnsureFinite(value);
                }
            }
        }

        private double ParsePower()
        {
            var value = ParseUnary();
            SkipWhiteSpace();
            if (Match('^'))
            {
                value = Math.Pow(value, ParsePower());
            }

            return EnsureFinite(value);
        }

        private double ParseUnary()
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

        private double ParsePercent()
        {
            var value = ParsePrimary();
            while (true)
            {
                SkipWhiteSpace();
                if (!Match('%'))
                {
                    return EnsureFinite(value);
                }

                value /= 100d;
            }
        }

        private double ParsePrimary()
        {
            SkipWhiteSpace();
            if (Match('('))
            {
                var value = ParseAddSubtract();
                if (!Match(')'))
                {
                    throw new InvalidOperationException("Missing closing parenthesis.");
                }

                return value;
            }

            if (MatchIdentifier("ANS"))
            {
                return lastAnswer;
            }

            if (Match('π'))
            {
                return Math.PI;
            }

            if (position < expression.Length && expression[position] == 'e')
            {
                position++;
                return Math.E;
            }

            if (position < expression.Length && char.IsLetter(expression[position]))
            {
                var identifier = ParseIdentifier();
                if (identifier.Equals("pi", StringComparison.OrdinalIgnoreCase))
                {
                    return Math.PI;
                }

                if (!Match('('))
                {
                    throw new InvalidOperationException($"Function '{identifier}' requires parentheses.");
                }

                var argument = ParseAddSubtract();
                if (!Match(')'))
                {
                    throw new InvalidOperationException("Missing closing parenthesis.");
                }

                return EvaluateFunction(identifier, argument);
            }

            var number = ParseNumber();
            SkipWhiteSpace();
            while (Match('!'))
            {
                number = Factorial(number);
                SkipWhiteSpace();
            }

            return number;
        }

        private double EvaluateFunction(string name, double argument)
        {
            return name.ToLowerInvariant() switch
            {
                "asinh" => EnsureFinite(Math.Asinh(argument)),
                "acosh" => argument >= 1d ? EnsureFinite(Math.Acosh(argument)) : throw new InvalidOperationException("Acosh requires a value greater than or equal to 1."),
                "atanh" => argument > -1d && argument < 1d ? EnsureFinite(Math.Atanh(argument)) : throw new InvalidOperationException("Atanh requires a value between -1 and 1."),
                "asin" => argument is >= -1d and <= 1d ? FromRadians(Math.Asin(argument)) : throw new InvalidOperationException("Asin requires a value between -1 and 1."),
                "acos" => argument is >= -1d and <= 1d ? FromRadians(Math.Acos(argument)) : throw new InvalidOperationException("Acos requires a value between -1 and 1."),
                "atan" => FromRadians(Math.Atan(argument)),
                "sinh" => EnsureFinite(Math.Sinh(argument)),
                "cosh" => EnsureFinite(Math.Cosh(argument)),
                "tanh" => EnsureFinite(Math.Tanh(argument)),
                "sin" => Math.Sin(ToRadians(argument)),
                "cos" => Math.Cos(ToRadians(argument)),
                "tan" => Tangent(argument),
                "sqrt" => SquareRoot(argument),
                "log" => argument > 0d ? Math.Log10(argument) : throw new InvalidOperationException("Logarithm requires a positive value."),
                "ln" => argument > 0d ? Math.Log(argument) : throw new InvalidOperationException("Logarithm requires a positive value."),
                "exp" => EnsureFinite(Math.Exp(argument)),
                _ => throw new InvalidOperationException($"Unknown function '{name}'.")
            };
        }

        private double ParseNumber()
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
            return double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
                ? EnsureFinite(value)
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

        private double FromRadians(double radians)
        {
            return angleMode switch
            {
                AngleMode.Degrees => radians * 180d / Math.PI,
                AngleMode.Gradians => radians * 200d / Math.PI,
                _ => radians
            };
        }

        private double ToRadians(double value)
        {
            return angleMode switch
            {
                AngleMode.Degrees => value * Math.PI / 180d,
                AngleMode.Gradians => value * Math.PI / 200d,
                _ => value
            };
        }

        private double Tangent(double value)
        {
            if (IsUndefinedTangentAngle(value))
            {
                throw new InvalidOperationException("Tangent is undefined for this angle.");
            }

            return Math.Tan(ToRadians(value));
        }

        private bool IsUndefinedTangentAngle(double value)
        {
            return angleMode switch
            {
                AngleMode.Degrees => IsCloseToModulo(value, 90d, 180d),
                AngleMode.Gradians => IsCloseToModulo(value, 100d, 200d),
                _ => false
            };
        }

        private static bool IsCloseToModulo(double value, double target, double period)
        {
            var normalized = value % period;
            if (normalized < 0d)
            {
                normalized += period;
            }

            return Math.Abs(normalized - target) <= 1e-10d;
        }

        private static double SquareRoot(double value)
        {
            return value >= 0d
                ? EnsureFinite(Math.Sqrt(value))
                : throw new InvalidOperationException("Square root requires a non-negative value.");
        }

        private static double Factorial(double value)
        {
            if (value < 0d || value != Math.Truncate(value) || value > 170d)
            {
                throw new InvalidOperationException("Factorial requires a non-negative integer up to 170.");
            }

            var result = 1d;
            for (var i = 2; i <= (int)value; i++)
            {
                result *= i;
            }

            return EnsureFinite(result);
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

        private static double EnsureFinite(double value)
        {
            return double.IsFinite(value)
                ? value
                : throw new OverflowException();
        }
    }
}

using System.Globalization;

namespace Calculator.Core;

internal sealed class ExpressionParser
{
    private readonly string expression;
    private readonly AngleMode angleMode;
    private int position;

    public ExpressionParser(string expression, AngleMode angleMode)
    {
        this.expression = expression;
        this.angleMode = angleMode;
    }

    public double Parse()
    {
        var value = ParseExpression();
        SkipWhiteSpace();

        if (!IsAtEnd)
        {
            throw Error($"Unexpected character '{Current}'");
        }

        return value;
    }

    private double ParseExpression()
    {
        var value = ParseTerm();

        while (true)
        {
            if (Match('+'))
            {
                value += ParseTerm();
            }
            else if (Match('-'))
            {
                value -= ParseTerm();
            }
            else
            {
                return value;
            }
        }
    }

    private double ParseTerm()
    {
        var value = ParsePower();

        while (true)
        {
            if (Match('*'))
            {
                value *= ParsePower();
            }
            else if (Match('/'))
            {
                var divisor = ParsePower();
                if (Math.Abs(divisor) < double.Epsilon)
                {
                    throw Error("Cannot divide by zero");
                }

                value /= divisor;
            }
            else
            {
                return value;
            }
        }
    }

    private double ParsePower()
    {
        var value = ParseUnary();

        if (Match('^'))
        {
            value = Math.Pow(value, ParsePower());
            EnsureReal(value);
        }

        return value;
    }

    private double ParseUnary()
    {
        if (Match('+'))
        {
            return ParseUnary();
        }

        if (Match('-'))
        {
            return -ParseUnary();
        }

        return ParsePostfix();
    }

    private double ParsePostfix()
    {
        var value = ParsePrimary();

        while (Match('!'))
        {
            value = Factorial(value);
        }

        return value;
    }

    private double ParsePrimary()
    {
        SkipWhiteSpace();

        if (Match('('))
        {
            var value = ParseExpression();
            Expect(')');
            return value;
        }

        if (char.IsDigit(Current) || Current == '.')
        {
            return ParseNumber();
        }

        if (char.IsLetter(Current))
        {
            var name = ParseIdentifier();

            if (string.Equals(name, "pi", StringComparison.OrdinalIgnoreCase))
            {
                return Math.PI;
            }

            if (string.Equals(name, "e", StringComparison.OrdinalIgnoreCase))
            {
                return Math.E;
            }

            Expect('(');
            var argument = ParseExpression();
            Expect(')');

            return EvaluateFunction(name, argument);
        }

        throw IsAtEnd ? Error("Unexpected end of expression") : Error($"Unexpected character '{Current}'");
    }

    private double ParseNumber()
    {
        SkipWhiteSpace();
        var start = position;

        while (char.IsDigit(Current) || Current == '.')
        {
            position++;
        }

        if (Current is 'e' or 'E')
        {
            position++;
            if (Current is '+' or '-')
            {
                position++;
            }

            while (char.IsDigit(Current))
            {
                position++;
            }
        }

        var text = expression[start..position];
        if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
        {
            throw Error($"Invalid number '{text}'");
        }

        return value;
    }

    private string ParseIdentifier()
    {
        SkipWhiteSpace();
        var start = position;

        while (char.IsLetter(Current))
        {
            position++;
        }

        return expression[start..position];
    }

    private double EvaluateFunction(string name, double argument)
    {
        var value = name.ToLowerInvariant() switch
        {
            "sin" => Math.Sin(ToRadians(argument)),
            "cos" => Math.Cos(ToRadians(argument)),
            "tan" => Math.Tan(ToRadians(argument)),
            "asin" => FromRadians(Math.Asin(argument)),
            "acos" => FromRadians(Math.Acos(argument)),
            "atan" => FromRadians(Math.Atan(argument)),
            "log" => Math.Log10(argument),
            "ln" => Math.Log(argument),
            "sqrt" => Math.Sqrt(argument),
            "exp" => Math.Exp(argument),
            _ => throw Error($"Unknown function '{name}'")
        };

        EnsureReal(value);
        return value;
    }

    private double ToRadians(double value)
    {
        return angleMode == AngleMode.Degrees ? value * Math.PI / 180d : value;
    }

    private double FromRadians(double value)
    {
        return angleMode == AngleMode.Degrees ? value * 180d / Math.PI : value;
    }

    private double Factorial(double value)
    {
        if (value < 0 || Math.Abs(value - Math.Round(value)) > 0.0000000001)
        {
            throw Error("Factorial requires a non-negative integer");
        }

        if (value > 170)
        {
            throw new OverflowException();
        }

        var result = 1d;
        for (var i = 2; i <= (int)Math.Round(value); i++)
        {
            result *= i;
        }

        return result;
    }

    private void Expect(char expected)
    {
        if (!Match(expected))
        {
            throw Error($"Expected '{expected}'");
        }
    }

    private bool Match(char expected)
    {
        SkipWhiteSpace();
        if (Current != expected)
        {
            return false;
        }

        position++;
        return true;
    }

    private void SkipWhiteSpace()
    {
        while (char.IsWhiteSpace(Current))
        {
            position++;
        }
    }

    private void EnsureReal(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            throw Error("Invalid calculation");
        }
    }

    private CalculatorParseException Error(string message)
    {
        return new CalculatorParseException(message);
    }

    private char Current => IsAtEnd ? '\0' : expression[position];

    private bool IsAtEnd => position >= expression.Length;
}

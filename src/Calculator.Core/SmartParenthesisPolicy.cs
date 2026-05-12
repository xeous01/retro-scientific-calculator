namespace Calculator.Core;

public static class SmartParenthesisPolicy
{
    public static string GetNextToken(string expression)
    {
        var trimmed = expression.TrimEnd();
        if (trimmed.Length == 0)
        {
            return "(";
        }

        var last = trimmed[^1];
        if (HasUnclosedParenthesis(trimmed) && IsCloseReady(last))
        {
            return ")";
        }

        return "(";
    }

    private static bool HasUnclosedParenthesis(string expression)
    {
        var depth = 0;
        foreach (var character in expression)
        {
            if (character == '(')
            {
                depth++;
            }
            else if (character == ')' && depth > 0)
            {
                depth--;
            }
        }

        return depth > 0;
    }

    private static bool IsCloseReady(char character)
    {
        return char.IsDigit(character) || character is ')' or '%' or 'π';
    }
}

namespace Calculator.Core;

public static class ResultLockedInputPolicy
{
    private static readonly HashSet<string> ChainOperators =
    [
        "+", "-", "−", "*", "×", "/", "÷", "^", "%", "!", "x²", "1/x"
    ];

    public static bool ShouldContinueFromResult(string key)
    {
        return ChainOperators.Contains(key);
    }
}

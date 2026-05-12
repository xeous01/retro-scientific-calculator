namespace Calculator.Core;

public static class ResultLockedInputPolicy
{
    public static bool ShouldContinueFromResult(string key)
    {
        return false;
    }
}

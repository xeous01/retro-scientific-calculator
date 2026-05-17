namespace Calculator.Core;

public static class BitwiseOperations
{
    public static long And(long left, long right) => left & right;

    public static long Or(long left, long right) => left | right;

    public static long Xor(long left, long right) => left ^ right;

    public static long Not(long value) => ~value;

    public static long ShiftLeft(long value, int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Shift amount must be non-negative.");
        }

        return amount >= 63 ? 0L : value << amount;
    }

    public static long ShiftRight(long value, int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Shift amount must be non-negative.");
        }

        return amount >= 63 ? (value < 0 ? -1L : 0L) : value >> amount;
    }
}

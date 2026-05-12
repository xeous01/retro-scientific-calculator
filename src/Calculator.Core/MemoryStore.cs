namespace Calculator.Core;

public sealed class MemoryStore
{
    private double value;

    public bool HasValue { get; private set; }

    public double Recall() => HasValue ? value : 0d;

    public void Save(double newValue)
    {
        value = newValue;
        HasValue = true;
    }

    public void Add(double amount)
    {
        value = Recall() + amount;
        HasValue = true;
    }

    public void Subtract(double amount)
    {
        value = Recall() - amount;
        HasValue = true;
    }

    public void Clear()
    {
        value = 0d;
        HasValue = false;
    }
}

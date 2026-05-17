namespace Calculator.Core;

public sealed class MemoryStore
{
    private decimal value;

    public bool HasValue { get; private set; }

    public decimal RecallDecimal() => HasValue ? value : 0m;

    public double Recall() => (double)RecallDecimal();

    public void Save(decimal newValue)
    {
        value = newValue;
        HasValue = true;
    }

    public void Save(double newValue) => Save((decimal)newValue);

    public void Add(decimal amount)
    {
        value = RecallDecimal() + amount;
        HasValue = true;
    }

    public void Add(double amount) => Add((decimal)amount);

    public void Subtract(decimal amount)
    {
        value = RecallDecimal() - amount;
        HasValue = true;
    }

    public void Subtract(double amount) => Subtract((decimal)amount);

    public void Clear()
    {
        value = 0m;
        HasValue = false;
    }
}

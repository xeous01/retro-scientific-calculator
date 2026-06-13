namespace Calculator.Core;

public sealed class MemoryStore
{
    private decimal decimalValue;
    private double approximateValue;
    private bool isApproximate;

    public bool HasValue { get; private set; }

    public bool IsApproximate => HasValue && isApproximate;

    public decimal RecallDecimal() => HasValue && !isApproximate ? decimalValue : 0m;

    public double Recall() => IsApproximate ? approximateValue : (double)RecallDecimal();

    public void Save(decimal newValue)
    {
        decimalValue = newValue;
        approximateValue = 0d;
        isApproximate = false;
        HasValue = true;
    }

    public void Save(double newValue) => Save((decimal)newValue);

    public void SaveApproximate(double newValue)
    {
        approximateValue = newValue;
        decimalValue = 0m;
        isApproximate = true;
        HasValue = true;
    }

    public void Add(decimal amount)
    {
        if (IsApproximate)
        {
            approximateValue += (double)amount;
            return;
        }

        Save(RecallDecimal() + amount);
    }

    public void Add(double amount) => Add((decimal)amount);

    public void AddApproximate(double amount)
    {
        SaveApproximate(Recall() + amount);
    }

    public void Subtract(decimal amount)
    {
        if (IsApproximate)
        {
            approximateValue -= (double)amount;
            return;
        }

        Save(RecallDecimal() - amount);
    }

    public void Subtract(double amount) => Subtract((decimal)amount);

    public void SubtractApproximate(double amount)
    {
        SaveApproximate(Recall() - amount);
    }

    public void Clear()
    {
        decimalValue = 0m;
        approximateValue = 0d;
        isApproximate = false;
        HasValue = false;
    }
}

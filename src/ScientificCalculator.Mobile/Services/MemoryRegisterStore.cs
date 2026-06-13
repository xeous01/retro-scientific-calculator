namespace ScientificCalculator.Mobile.Services;

public sealed class MemoryRegisterStore : IMemoryRegisterStore
{
    private const string HasValueKey = "calculator.memory.hasValue";
    private const string ValueKey = "calculator.memory.value";

    public MemoryRegisterSnapshot Load()
    {
        if (!Preferences.Default.Get(HasValueKey, false))
        {
            return new MemoryRegisterSnapshot(false, string.Empty);
        }

        var valueText = Preferences.Default.Get(ValueKey, string.Empty);
        return string.IsNullOrWhiteSpace(valueText)
            ? new MemoryRegisterSnapshot(false, string.Empty)
            : new MemoryRegisterSnapshot(true, valueText);
    }

    public void Save(string valueText)
    {
        if (string.IsNullOrWhiteSpace(valueText))
        {
            Clear();
            return;
        }

        Preferences.Default.Set(HasValueKey, true);
        Preferences.Default.Set(ValueKey, valueText);
    }

    public void Clear()
    {
        Preferences.Default.Remove(HasValueKey);
        Preferences.Default.Remove(ValueKey);
    }
}

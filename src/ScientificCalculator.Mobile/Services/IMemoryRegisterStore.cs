namespace ScientificCalculator.Mobile.Services;

public readonly record struct MemoryRegisterSnapshot(bool HasValue, string ValueText);

public interface IMemoryRegisterStore
{
    MemoryRegisterSnapshot Load();

    void Save(string valueText);

    void Clear();
}

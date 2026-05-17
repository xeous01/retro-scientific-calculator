using Calculator.Core;

namespace Calculator.Core.Tests;

public sealed class MemoryStoreTests
{
    [Fact]
    public void MemoryStore_SavesAddsSubtractsRecallsAndClearsValue()
    {
        var memory = new MemoryStore();

        memory.Save(10d);
        memory.Add(5d);
        memory.Subtract(3d);

        Assert.True(memory.HasValue);
        Assert.Equal(12, memory.Recall(), 10);

        memory.Clear();

        Assert.False(memory.HasValue);
        Assert.Equal(0, memory.Recall(), 10);
    }
}

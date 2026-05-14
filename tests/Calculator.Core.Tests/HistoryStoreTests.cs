using Calculator.Core;

namespace Calculator.Core.Tests;

public sealed class HistoryStoreTests
{
    [Fact]
    public void Constructor_RejectsNonPositiveCapacity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new HistoryStore(0));
    }

    [Fact]
    public void Add_InsertsNewestFirstAndTrimsToCapacity()
    {
        var store = new HistoryStore(capacity: 2);

        store.Add("1+1", 2);
        store.Add("2+2", 4);
        store.Add("3+3", 6);

        Assert.Equal(2, store.Entries.Count);
        Assert.Equal("3+3", store.Entries[0].Expression);
        Assert.Equal(6, store.Entries[0].Result);
        Assert.Equal("2+2", store.Entries[1].Expression);
    }

    [Fact]
    public void Clear_RemovesAllEntries()
    {
        var store = new HistoryStore();
        store.Add("1+1", 2);

        store.Clear();

        Assert.Empty(store.Entries);
    }
}

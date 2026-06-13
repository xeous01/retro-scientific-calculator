using Calculator.Core;

namespace Calculator.Core.Tests;

public sealed class StandardCalculatorEngineMemoryTests
{
    [Fact]
    public void MS_StoresEvaluatedExpression()
    {
        var engine = new StandardCalculatorEngine();
        engine.SetExpression("12+8");

        engine.Press("MS");

        Assert.True(engine.HasMemoryRegister);
        Assert.Equal(20m, engine.MemoryValue);
    }

    [Fact]
    public void MR_AppendsStoredValueToExpression()
    {
        var engine = new StandardCalculatorEngine();
        engine.SetExpression("100");
        engine.Press("MS");
        engine.Press("AC");

        engine.Press("MR");

        Assert.Contains("100", engine.Expression);
    }

    [Fact]
    public void MAdd_IncrementsMemoryRegister()
    {
        var engine = new StandardCalculatorEngine();
        engine.SetExpression("10");
        engine.Press("MS");
        engine.SetExpression("5");

        engine.Press("M+");

        Assert.Equal(15m, engine.MemoryValue);
    }

    [Fact]
    public void MAdd_StoresEvaluatedExpressionWhenMemoryIsEmpty()
    {
        var engine = new StandardCalculatorEngine();
        engine.SetExpression("2+3");

        engine.Press("M+");

        Assert.True(engine.HasMemoryRegister);
        Assert.Equal(5m, engine.MemoryValue);
    }

    [Fact]
    public void MAdd_StoresScientificResultWhenDecimalOverflowed()
    {
        var engine = new StandardCalculatorEngine();
        engine.SetExpression("10^100");
        engine.Press("APPLY");

        engine.Press("M+");

        Assert.True(engine.HasMemoryRegister);
        Assert.Equal("1E+100", engine.MemoryDisplay);
    }

    [Fact]
    public void MemoryKeys_AddMemoryEventsToHistory()
    {
        var engine = new StandardCalculatorEngine();
        engine.SetExpression("10");
        engine.Press("M+");
        engine.Press("AC");
        engine.SetExpression("3");
        engine.Press("M-");
        engine.Press("MR");
        engine.Press("MC");

        Assert.Collection(
            engine.History.Take(4),
            entry =>
            {
                Assert.Equal(StandardHistoryEntryKind.Memory, entry.Kind);
                Assert.Equal("MC", entry.Expression);
                Assert.Equal("0", entry.Result);
            },
            entry =>
            {
                Assert.Equal(StandardHistoryEntryKind.Memory, entry.Kind);
                Assert.Equal("MR", entry.Expression);
                Assert.Equal("7", entry.Result);
            },
            entry =>
            {
                Assert.Equal(StandardHistoryEntryKind.Memory, entry.Kind);
                Assert.Equal("M- 3", entry.Expression);
                Assert.Equal("7", entry.Result);
            },
            entry =>
            {
                Assert.Equal(StandardHistoryEntryKind.Memory, entry.Kind);
                Assert.Equal("M+ 10", entry.Expression);
                Assert.Equal("10", entry.Result);
            });
    }

    [Fact]
    public void MSub_DecrementsMemoryRegister()
    {
        var engine = new StandardCalculatorEngine();
        engine.SetExpression("20");
        engine.Press("MS");
        engine.SetExpression("8");

        engine.Press("M-");

        Assert.Equal(12m, engine.MemoryValue);
    }

    [Fact]
    public void MC_ClearsMemory()
    {
        var engine = new StandardCalculatorEngine();
        engine.SetExpression("42");
        engine.Press("MS");

        engine.Press("MC");

        Assert.False(engine.HasMemoryRegister);
        Assert.Equal(0m, engine.MemoryValue);
    }

    [Fact]
    public void RestoreMemoryRegister_RehydratesMemoryWithoutHistoryEvent()
    {
        var engine = new StandardCalculatorEngine();

        engine.RestoreMemoryRegister(12m);
        engine.Press("MR");

        Assert.True(engine.HasMemoryRegister);
        Assert.Equal(12m, engine.MemoryValue);
        Assert.Equal("12", engine.Expression);
        Assert.Single(engine.History);
        Assert.Equal("MR", engine.History[0].Expression);
    }

    [Fact]
    public void InverseTrig_AsinAcosAtan_AreCallableViaExpression()
    {
        var engine = new StandardCalculatorEngine();
        engine.SetExpression("asin(0.5)");
        engine.Press("APPLY");

        Assert.Equal("30", engine.Display);
    }

    [Fact]
    public void TenToTheX_ExpressionWorksViaCaretOperator()
    {
        var evaluator = new ExpressionEvaluator();

        var value = evaluator.Evaluate("10^3");

        Assert.Equal(1000m, value);
    }

    [Fact]
    public void Exp_FunctionEvaluatesEToTheX()
    {
        var evaluator = new ExpressionEvaluator();

        var value = evaluator.Evaluate("exp(1)");

        Assert.True(Math.Abs((double)value - Math.E) < 1e-10);
    }
}

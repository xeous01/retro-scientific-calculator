using Calculator.Core;

namespace Calculator.Core.Tests;

public sealed class StandardCalculatorEngineTests
{
    [Fact]
    public void Press_CalculatesBasicAddition()
    {
        var calculator = new StandardCalculatorEngine();

        Press(calculator, "1", "+", "2", "=");

        Assert.Equal("3", calculator.Display);
        Assert.Equal("1+2 = 3", calculator.History[0].Display);
    }

    [Fact]
    public void Press_CalculatesMultiplication()
    {
        var calculator = new StandardCalculatorEngine();

        Press(calculator, "8", "×", "7", "=");

        Assert.Equal("56", calculator.Display);
    }

    [Fact]
    public void Press_ReportsDivisionByZero()
    {
        var calculator = new StandardCalculatorEngine();

        Press(calculator, "9", "÷", "0", "=");

        Assert.Equal("Error", calculator.Display);
    }

    [Fact]
    public void Press_BackspaceRemovesLastDigit()
    {
        var calculator = new StandardCalculatorEngine();

        Press(calculator, "1", "2", "3", "⌫");

        Assert.Equal("12", calculator.Expression);
    }

    [Fact]
    public void Press_PercentConvertsCurrentEntry()
    {
        var calculator = new StandardCalculatorEngine();

        Press(calculator, "5", "%", "=");

        Assert.Equal("0.05", calculator.Display);
    }

    [Fact]
    public void ClearHistory_RemovesPreviousEntries()
    {
        var calculator = new StandardCalculatorEngine();
        Press(calculator, "1", "+", "2", "=");

        calculator.ClearHistory();

        Assert.Empty(calculator.History);
    }

    [Fact]
    public void Press_KeepsFullExpressionInHistory()
    {
        var calculator = new StandardCalculatorEngine();

        Press(calculator, "2", "×", "3", "÷", "3", "=");

        Assert.Equal("2", calculator.Display);
        Assert.Equal("2×3÷3 = 2", calculator.History[0].Display);
    }

    [Fact]
    public void Press_EvaluatesParenthesesAndPowers()
    {
        var calculator = new StandardCalculatorEngine();

        Press(calculator, "(", "5", "+", "7", ")", "^", "2", "=");

        Assert.Equal("144", calculator.Display);
        Assert.Equal("(5+7)^2 = 144", calculator.History[0].Display);
    }

    [Fact]
    public void Press_EvaluatesImplicitMultiplicationBeforeParentheses()
    {
        var calculator = new StandardCalculatorEngine();

        Press(calculator, "1", "+", "2", "(", "3", "+", "5", ")", "=");

        Assert.Equal("17", calculator.Display);
        Assert.Equal("1+2(3+5) = 17", calculator.History[0].Display);
    }

    [Fact]
    public void Press_EvaluatesSquareRoot()
    {
        var calculator = new StandardCalculatorEngine();

        Press(calculator, "√", "(", "9", ")", "=");

        Assert.Equal("3", calculator.Display);
    }

    [Fact]
    public void Press_EvaluatesPi()
    {
        var calculator = new StandardCalculatorEngine();

        Press(calculator, "π", "=");

        Assert.Equal("3.14159265358979", calculator.Display);
    }

    [Fact]
    public void Press_PreservesLongResultsForUiTruncation()
    {
        var calculator = new StandardCalculatorEngine();

        calculator.SetExpression("1234567890123456789012345678+1");
        calculator.Press("=");

        Assert.Equal("1234567890123456789012345679", calculator.Display);
    }

    [Fact]
    public void Press_FallsBackToScientificNotationForDecimalOverflow()
    {
        var calculator = new StandardCalculatorEngine();

        calculator.SetExpression("10^100");
        calculator.Press("=");

        Assert.Equal("1E+100", calculator.Display);
        Assert.Equal(CalculatorErrorKind.None, calculator.LastError);
    }

    [Fact]
    public void Press_FallsBackToScientificNotationForOversizedIntegerMultiplication()
    {
        var calculator = new StandardCalculatorEngine();

        calculator.SetExpression("999999999999999999999999999999×999999999999999999999999999999");
        calculator.Press("=");

        Assert.Equal("1E+60", calculator.Display);
        Assert.Equal(CalculatorErrorKind.None, calculator.LastError);
    }

    [Fact]
    public void Press_CanUseScientificFallbackResultAsAns()
    {
        var calculator = new StandardCalculatorEngine();
        calculator.SetExpression("10^100");
        calculator.Press("=");

        calculator.SetExpression("ANS×2");
        calculator.Press("=");

        Assert.Equal("2E+100", calculator.Display);
    }

    [Fact]
    public void TryPreviewExpression_FallsBackToScientificNotationForDecimalOverflow()
    {
        var calculator = new StandardCalculatorEngine();

        var previewed = calculator.TryPreviewExpression("10^100", out var result);

        Assert.True(previewed);
        Assert.Equal("1E+100", result);
    }

    [Fact]
    public void Press_DoesNotUseScientificFallbackForDomainErrors()
    {
        var calculator = new StandardCalculatorEngine();

        calculator.SetExpression("sqrt(-1)");
        calculator.Press("=");

        Assert.Equal("Error", calculator.Display);
        Assert.Equal(CalculatorErrorKind.DomainError, calculator.LastError);
    }

    [Fact]
    public void Press_DoesNotUseScientificFallbackForDivideByZero()
    {
        var calculator = new StandardCalculatorEngine();

        calculator.SetExpression("1/0");
        calculator.Press("=");

        Assert.Equal("Error", calculator.Display);
        Assert.Equal(CalculatorErrorKind.DivideByZero, calculator.LastError);
    }

    [Fact]
    public void Press_EvaluatesScientificFunctionsInDegreeMode()
    {
        var calculator = new StandardCalculatorEngine();

        calculator.SetExpression("sin(30)+cos(60)+tan(45)");
        calculator.Press("=");

        Assert.Equal("2", calculator.Display);
    }

    [Fact]
    public void Press_EvaluatesScientificFunctionsInRadianMode()
    {
        var calculator = new StandardCalculatorEngine();
        calculator.ToggleAngleMode();

        calculator.SetExpression("sin(π/2)+cos(0)");
        calculator.Press("=");

        Assert.Equal("2", calculator.Display);
    }

    [Fact]
    public void Press_EvaluatesLogLnEAndFactorial()
    {
        var calculator = new StandardCalculatorEngine();

        calculator.SetExpression("log(100)+ln(e)+5!");
        calculator.Press("=");

        Assert.Equal("123", calculator.Display);
    }

    [Fact]
    public void Press_InsertsLastAnswerToken()
    {
        var calculator = new StandardCalculatorEngine();
        Press(calculator, "1", "+", "2", "=");
        calculator.Press("AC");

        Press(calculator, "ANS", "×", "4", "=");

        Assert.Equal("12", calculator.Display);
        Assert.Equal("ANS×4", calculator.History[0].Expression);
    }

    [Fact]
    public void ToggleAngleMode_SwitchesBetweenDegreesAndRadians()
    {
        var calculator = new StandardCalculatorEngine();

        Assert.Equal(AngleMode.Degrees, calculator.AngleMode);

        calculator.ToggleAngleMode();

        Assert.Equal(AngleMode.Radians, calculator.AngleMode);
    }

    [Fact]
    public void Press_FallsBackToScientificNotationForTinyPowerResult()
    {
        var calculator = new StandardCalculatorEngine();

        calculator.SetExpression("69 ÷ (256) ^ 96");
        var exception = Record.Exception(() => calculator.Press("="));

        Assert.Null(exception);
        Assert.Equal("4.44439265102202E-230", calculator.Display);
        Assert.Equal(CalculatorErrorKind.None, calculator.LastError);
    }

    [Fact]
    public void UseHistoryResult_LoadsExpressionForEditing()
    {
        var calculator = new StandardCalculatorEngine();
        Press(calculator, "2", "×", "3", "=");

        calculator.UseHistoryResult(calculator.History[0]);

        Assert.Equal("2×3", calculator.Expression);
        Assert.Equal("6", calculator.Display);
    }

    [Fact]
    public void LoadHistory_RestoresPreviousEntries()
    {
        var calculator = new StandardCalculatorEngine();
        var createdAt = new DateTimeOffset(2026, 5, 12, 17, 30, 45, TimeSpan.FromHours(9));
        var entries = new[]
        {
            new StandardHistoryEntry("1+2", "3", createdAt, "first memo"),
            new StandardHistoryEntry("4×5", "20")
        };

        calculator.LoadHistory(entries);

        Assert.Equal(2, calculator.History.Count);
        Assert.Equal("1+2 = 3", calculator.History[0].Display);
        Assert.Equal(createdAt, calculator.History[0].CreatedAt);
        Assert.Equal("first memo", calculator.History[0].Note);
        Assert.Equal("4×5 = 20", calculator.History[1].Display);
        Assert.NotEqual(default, calculator.History[1].CreatedAt);
    }

    [Fact]
    public void LoadHistory_RespectsHistoryLimit()
    {
        var calculator = new StandardCalculatorEngine();
        var entries = Enumerable.Range(1, 15)
            .Select(value => new StandardHistoryEntry(value.ToString(), value.ToString()));

        calculator.LoadHistory(entries);

        Assert.Equal(10, calculator.History.Count);
        Assert.Equal("1", calculator.History[0].Expression);
        Assert.Equal("10", calculator.History[^1].Expression);
    }

    [Fact]
    public void Press_CapsHistoryAtTenEntries()
    {
        var calculator = new StandardCalculatorEngine();

        foreach (var value in Enumerable.Range(1, 12))
        {
            calculator.SetExpression($"{value}+1");
            calculator.Press("=");
        }

        Assert.Equal(10, calculator.History.Count);
        Assert.Equal("12+1", calculator.History[0].Expression);
        Assert.Equal("3+1", calculator.History[^1].Expression);
    }

    [Fact]
    public void Press_AddsCreationTimeToHistoryEntry()
    {
        var calculator = new StandardCalculatorEngine();
        var before = DateTimeOffset.Now;

        Press(calculator, "1", "+", "2", "=");

        var after = DateTimeOffset.Now;
        Assert.InRange(calculator.History[0].CreatedAt, before, after);
        Assert.Matches(@"\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}", calculator.History[0].CreatedAtDisplay);
    }

    [Fact]
    public void UpdateHistoryNote_SavesTrimmedMemo()
    {
        var calculator = new StandardCalculatorEngine();
        Press(calculator, "1", "+", "2", "=");

        calculator.UpdateHistoryNote(calculator.History[0], "  important total  ");

        Assert.Equal("important total", calculator.History[0].Note);
        Assert.True(calculator.History[0].HasNote);
    }

    [Fact]
    public void SetNextHistoryNote_AttachesMemoToNextCalculationOnly()
    {
        var calculator = new StandardCalculatorEngine();

        calculator.SetNextHistoryNote("  quote check  ");
        Press(calculator, "4", "+", "5", "=");
        Press(calculator, "1", "+", "2", "=");

        Assert.Equal("quote check", calculator.History[1].Note);
        Assert.True(calculator.History[1].HasNote);
        Assert.Equal(string.Empty, calculator.History[0].Note);
    }

    [Fact]
    public void TryPreviewExpression_ReturnsResultWithoutAddingHistory()
    {
        var calculator = new StandardCalculatorEngine();

        var previewed = calculator.TryPreviewExpression("1+2×3", out var result);

        Assert.True(previewed);
        Assert.Equal("7", result);
        Assert.Equal("0", calculator.Display);
        Assert.Empty(calculator.History);
    }

    [Fact]
    public void TryPreviewExpression_UsesLastAnswerWithoutMutatingIt()
    {
        var calculator = new StandardCalculatorEngine();
        Press(calculator, "1", "+", "2", "=");
        var historyCount = calculator.History.Count;

        var previewed = calculator.TryPreviewExpression("ANS×4", out var result);

        Assert.True(previewed);
        Assert.Equal("12", result);
        Assert.Equal("3", calculator.Display);
        Assert.Equal(historyCount, calculator.History.Count);
    }

    [Fact]
    public void TryPreviewExpression_ReturnsFalseForIncompleteExpression()
    {
        var calculator = new StandardCalculatorEngine();

        var previewed = calculator.TryPreviewExpression("1+", out var result);

        Assert.False(previewed);
        Assert.Equal(string.Empty, result);
        Assert.Equal("0", calculator.Display);
        Assert.Empty(calculator.History);
    }

    [Fact]
    public void TryPreviewExpression_ReturnsFalseForOpenParenthesisExpression()
    {
        var calculator = new StandardCalculatorEngine();

        var previewed = calculator.TryPreviewExpression("1000+(", out var result);

        Assert.False(previewed);
        Assert.Equal(string.Empty, result);
        Assert.Equal("0", calculator.Display);
        Assert.Empty(calculator.History);
    }

    [Fact]
    public void DeleteHistoryEntry_RemovesOnlyMatchingEntry()
    {
        var calculator = new StandardCalculatorEngine();
        Press(calculator, "1", "+", "1", "=");
        calculator.Press("AC");
        Press(calculator, "2", "+", "2", "=");
        calculator.Press("AC");
        Press(calculator, "3", "+", "3", "=");
        var entryToDelete = calculator.History[1];

        var deleted = calculator.DeleteHistoryEntry(entryToDelete);

        Assert.True(deleted);
        Assert.Equal(2, calculator.History.Count);
        Assert.Equal("3+3", calculator.History[0].Expression);
        Assert.Equal("1+1", calculator.History[1].Expression);
    }

    [Fact]
    public void DeleteHistoryEntry_PreservesOtherEntriesAndMemos()
    {
        var calculator = new StandardCalculatorEngine();
        calculator.SetNextHistoryNote("keep this");
        Press(calculator, "1", "+", "1", "=");
        calculator.Press("AC");
        calculator.SetNextHistoryNote("remove this");
        Press(calculator, "2", "+", "2", "=");
        calculator.Press("AC");
        calculator.SetNextHistoryNote("also keep this");
        Press(calculator, "3", "+", "3", "=");

        calculator.DeleteHistoryEntry(calculator.History[1]);

        Assert.Equal(["also keep this", "keep this"], calculator.History.Select(entry => entry.Note));
    }

    [Fact]
    public void DeleteHistoryEntry_ReturnsFalseForStaleEntry()
    {
        var calculator = new StandardCalculatorEngine();
        Press(calculator, "1", "+", "1", "=");
        var staleEntry = new StandardHistoryEntry("9+9", "18", DateTimeOffset.Now);

        var deleted = calculator.DeleteHistoryEntry(staleEntry);

        Assert.False(deleted);
        Assert.Single(calculator.History);
        Assert.Equal("1+1", calculator.History[0].Expression);
    }

    private static void Press(StandardCalculatorEngine calculator, params string[] keys)
    {
        foreach (var key in keys)
        {
            calculator.Press(key);
        }
    }
}

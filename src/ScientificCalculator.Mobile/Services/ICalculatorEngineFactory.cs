using Calculator.Core;

namespace ScientificCalculator.Mobile.Services;

public interface ICalculatorEngineFactory
{
    StandardCalculatorEngine CreateStandardEngine();
}

public sealed class CalculatorEngineFactory : ICalculatorEngineFactory
{
    public StandardCalculatorEngine CreateStandardEngine()
    {
        return new StandardCalculatorEngine();
    }
}

namespace ScientificCalculator.Mobile.Services;

public enum CalculatorTheme
{
    CasioGreen,
    PureDark,
    SolarLight,
    Sepia
}

public sealed class ThemeChangedEventArgs(CalculatorTheme theme) : EventArgs
{
    public CalculatorTheme Theme { get; } = theme;
}

public interface IThemeService
{
    CalculatorTheme CurrentTheme { get; }

    IReadOnlyList<CalculatorTheme> Themes { get; }

    event EventHandler<ThemeChangedEventArgs>? ThemeChanged;

    void ApplyTheme(CalculatorTheme theme);
}

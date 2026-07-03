namespace ScientificCalculator.Mobile.Services;

public static class AppEdition
{
#if RETROSCICALC_PRO
    public const bool IsPro = true;
    public const int DefaultHapticIntensity = 5;
    public const int DefaultSoundVolume = 4;

    public static IReadOnlyList<CalculatorTheme> SupportedThemes { get; } =
    [
        CalculatorTheme.ClassicGreen,
        CalculatorTheme.PureDark,
        CalculatorTheme.BrushedAluminum,
        CalculatorTheme.EngineerWorkstation
    ];

    public static string[] ToolOptionKeys { get; } =
    [
        "Tools_UnitConverter",
        "Settings_Currency",
        "Tools_Statistics",
        "Tools_Graph",
        "Settings_Programmer"
    ];
#else
    public const bool IsPro = false;
    public const int DefaultHapticIntensity = 0;
    public const int DefaultSoundVolume = 0;

    public static IReadOnlyList<CalculatorTheme> SupportedThemes { get; } =
    [
        CalculatorTheme.ClassicGreen
    ];

    public static string[] ToolOptionKeys { get; } =
    [
        "Tools_UnitConverter",
        "Tools_Statistics",
        "Tools_Graph"
    ];
#endif
}

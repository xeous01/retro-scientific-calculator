using ScientificCalculator.Mobile.Resources.Themes;

namespace ScientificCalculator.Mobile.Services;

public sealed partial class ThemeService : IThemeService
{
    private const string ThemePreferenceKey = "settings.theme";
    private const string ThemeDictionaryNameKey = "ThemeDictionaryName";

    public ThemeService()
    {
        CurrentTheme = ReadSavedTheme();
        EnsureThemeApplied(CurrentTheme);
        ApplyPlatformSystemBars(CurrentTheme);
    }

    public CalculatorTheme CurrentTheme { get; private set; }

    public IReadOnlyList<CalculatorTheme> Themes { get; } = [CalculatorTheme.ClassicGreen];

    public event EventHandler<ThemeChangedEventArgs>? ThemeChanged;

    public static void ApplyCurrentPlatformSystemBars()
    {
        ApplyPlatformSystemBars(ReadSavedTheme());
    }

    public void ApplyTheme(CalculatorTheme theme)
    {
        theme = NormalizeSupportedTheme(theme);
        CurrentTheme = theme;
        Preferences.Default.Set(ThemePreferenceKey, theme.ToString());
        EnsureThemeApplied(theme, forceReplace: true);
        ApplyPlatformSystemBars(theme);

        ThemeChanged?.Invoke(this, new ThemeChangedEventArgs(theme));
    }

    private static void EnsureThemeApplied(CalculatorTheme theme, bool forceReplace = false)
    {
        var resources = Application.Current?.Resources;
        if (resources is not null)
        {
            ReplaceThemeDictionary(resources, theme, forceReplace);
        }
    }

    private static CalculatorTheme ReadSavedTheme()
    {
        var saved = Preferences.Default.Get(ThemePreferenceKey, CalculatorTheme.ClassicGreen.ToString());
        return Enum.TryParse<CalculatorTheme>(saved, out var theme)
            ? NormalizeSupportedTheme(theme)
            : CalculatorTheme.ClassicGreen;
    }

    private static CalculatorTheme NormalizeSupportedTheme(CalculatorTheme theme)
    {
        return theme == CalculatorTheme.ClassicGreen
            ? theme
            : CalculatorTheme.ClassicGreen;
    }

    private static void ReplaceThemeDictionary(ResourceDictionary resources, CalculatorTheme theme, bool forceReplace)
    {
        if (!forceReplace && HasThemeDictionary(resources, theme))
        {
            return;
        }

        var themeDictionaries = resources.MergedDictionaries
            .Where(dictionary => dictionary.ContainsKey(ThemeDictionaryNameKey))
            .ToList();
        var themeDictionary = CreateThemeDictionary(theme);

        foreach (var dictionary in themeDictionaries)
        {
            resources.MergedDictionaries.Remove(dictionary);
        }

        resources.MergedDictionaries.Add(themeDictionary);
        PublishThemeResources(resources, themeDictionary);
    }

    private static void PublishThemeResources(ResourceDictionary resources, ResourceDictionary themeDictionary)
    {
        foreach (var key in themeDictionary.Keys)
        {
            if (key is string stringKey && string.Equals(stringKey, ThemeDictionaryNameKey, StringComparison.Ordinal))
            {
                continue;
            }

            resources[key] = themeDictionary[key];
        }
    }

    private static bool HasThemeDictionary(ResourceDictionary resources, CalculatorTheme theme)
    {
        var themeName = theme.ToString();
        return resources.MergedDictionaries.Any(dictionary =>
            dictionary.TryGetValue(ThemeDictionaryNameKey, out var value)
            && string.Equals(value?.ToString(), themeName, StringComparison.Ordinal));
    }

    private static ResourceDictionary CreateThemeDictionary(CalculatorTheme theme)
    {
        return theme switch
        {
            CalculatorTheme.PureDark => new PureDark(),
            CalculatorTheme.BrushedAluminum => new BrushedAluminum(),
            CalculatorTheme.EngineerWorkstation => new EngineerWorkstation(),
            _ => new ClassicGreen()
        };
    }

    static partial void ApplyPlatformSystemBars(CalculatorTheme theme);
}

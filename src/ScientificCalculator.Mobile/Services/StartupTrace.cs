using System.Diagnostics;

namespace ScientificCalculator.Mobile.Services;

internal static class StartupTrace
{
    private static readonly Stopwatch Watch = Stopwatch.StartNew();

    [Conditional("RETROSCICALC_STARTUP_TRACE")]
    public static void Mark(string name)
    {
#if ANDROID
        Android.Util.Log.Info("RetroSciStartup", $"{Watch.ElapsedMilliseconds}ms {name}");
#else
        Debug.WriteLine($"RetroSciStartup {Watch.ElapsedMilliseconds}ms {name}");
#endif
    }
}

namespace ScientificCalculator.Mobile;

public partial class App : Application
{
    private readonly Services.ICrashLogService crashLogService;

    public App(Services.ICrashLogService crashLogService, IServiceProvider services)
    {
        this.crashLogService = crashLogService;
        RegisterGlobalExceptionHandlers();
        InitializeComponent();
        _ = services.GetRequiredService<Services.IThemeService>();
#if ANDROID
        if (crashLogService.HasCrashLog())
        {
            Android.Util.Log.Info("RetroSciCalc", $"Crash log present: {crashLogService.LogFilePath}");
        }
#endif
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(new AppShell());
        return window;
    }

    private void RegisterGlobalExceptionHandlers()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception exception)
            {
                WriteCrashLogWithTimeout(exception, "AppDomain.UnhandledException");
            }
        };

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            _ = crashLogService.WriteAsync(args.Exception, "TaskScheduler.UnobservedTaskException");
            args.SetObserved();
        };

#if ANDROID
        Android.Runtime.AndroidEnvironment.UnhandledExceptionRaiser += (_, args) =>
        {
            WriteCrashLogWithTimeout(args.Exception, "AndroidEnvironment.UnhandledExceptionRaiser");
        };
#endif
    }

    private void WriteCrashLogWithTimeout(Exception exception, string source)
    {
        try
        {
            Task.Run(() => crashLogService.WriteAsync(exception, source)).Wait(TimeSpan.FromSeconds(2));
        }
        catch (Exception)
        {
            // Crash logging must never escalate into a second fault — drop the log if it times out or throws.
        }
    }
}

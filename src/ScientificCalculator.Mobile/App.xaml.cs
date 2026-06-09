namespace ScientificCalculator.Mobile;

public partial class App : Application
{
    private readonly Services.ICrashLogService crashLogService;
    private readonly IServiceProvider services;

    public App(Services.ICrashLogService crashLogService, IServiceProvider services)
    {
        Services.StartupTrace.Mark("App:ctor:start");
        this.crashLogService = crashLogService;
        this.services = services;
        RegisterGlobalExceptionHandlers();
        Services.StartupTrace.Mark("App:handlers-registered");
        InitializeComponent();
        Services.StartupTrace.Mark("App:InitializeComponent:done");
        _ = services.GetRequiredService<Services.IThemeService>();
        Services.StartupTrace.Mark("App:theme-service:done");
#if ANDROID
        if (crashLogService.HasCrashLog())
        {
            Android.Util.Log.Info("RetroSciCalc", $"Crash log present: {crashLogService.LogFilePath}");
        }
#endif
        Services.StartupTrace.Mark("App:ctor:end");
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        Services.StartupTrace.Mark("CreateWindow:start");
        var mainPage = new MainPage(services.GetRequiredService<ViewModels.MainViewModel>());
        var window = new Window(mainPage);
        Services.StartupTrace.Mark("CreateWindow:end");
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

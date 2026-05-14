namespace ScientificCalculator.Mobile;

public partial class App : Application
{
    private readonly Services.ICrashLogService crashLogService;

    public App(Services.ICrashLogService crashLogService)
    {
        this.crashLogService = crashLogService;
        RegisterGlobalExceptionHandlers();
        InitializeComponent();
#if ANDROID
        if (crashLogService.HasCrashLog())
        {
            Android.Util.Log.Info("RetroSciCalc", $"Crash log present: {crashLogService.LogFilePath}");
        }
#endif
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new AppShell());
    }

    private void RegisterGlobalExceptionHandlers()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception exception)
            {
                crashLogService.WriteAsync(exception, "AppDomain.UnhandledException").GetAwaiter().GetResult();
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
            crashLogService.WriteAsync(args.Exception, "AndroidEnvironment.UnhandledExceptionRaiser").GetAwaiter().GetResult();
        };
#endif
    }
}

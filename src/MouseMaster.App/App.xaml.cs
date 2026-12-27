using Microsoft.UI.Xaml;

namespace MouseMaster.App;

public partial class App : Application
{
    private MainWindow? _window;

    public App()
    {
        InitializeComponent();
        UnhandledException += (_, e) => AppLog.Write("UnhandledException", e.Exception);
    }

    public MainWindow? MainWindow => _window;
    public static MainWindow? MainWindowInstance => (Current as App)?._window;

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        var minimized = Environment.GetCommandLineArgs()
            .Any(a => a.Equals("--minimized", StringComparison.OrdinalIgnoreCase) || a.Equals("-minimized", StringComparison.OrdinalIgnoreCase));
        _window = new MainWindow(minimized);
        _window.Activate();
    }
}

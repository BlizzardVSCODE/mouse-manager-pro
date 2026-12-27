using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;

namespace MouseMaster.App;

internal static class Program
{
    private const string MutexName = @"Local\MouseMaster.SingleInstance";
    private const string ShowEventName = @"Local\MouseMaster.ShowWindow";

    [STAThread]
    private static void Main(string[] args)
    {
        using var mutex = new Mutex(true, MutexName, out var isNew);
        // Screenshot runs must work even while the normal app is already open.
        var shotMode = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("MM_SHOT_DIR"));
        if (!isNew && !shotMode)
        {
            // A second start only asks the running instance to show its window.
            try
            {
                using var ev = EventWaitHandle.OpenExisting(ShowEventName);
                ev.Set();
            }
            catch { /* the first instance is still starting */ }
            return;
        }

        using var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => AppLog.Write("UnhandledException", e.ExceptionObject as Exception);

        var showThread = new Thread(() =>
        {
            while (true)
            {
                try
                {
                    if (!showEvent.WaitOne()) continue;
                }
                catch
                {
                    return;
                }
                try
                {
                    App.MainWindowInstance?.DispatcherQueue.TryEnqueue(() => App.MainWindowInstance?.ShowFromTray());
                }
                catch { /* window is closing */ }
            }
        })
        {
            IsBackground = true,
            Name = "MouseMaster.ShowSignal",
        };
        showThread.Start();

        WinRT.ComWrappersSupport.InitializeComWrappers();
        Application.Start(_ =>
        {
            var context = new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread());
            SynchronizationContext.SetSynchronizationContext(context);
            var app = new App();
            app.UnhandledException += (_, e) => AppLog.Write("ThreadException", e.Exception);
        });
    }
}

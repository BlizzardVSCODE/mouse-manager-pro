using MouseMaster.App;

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
        Application.SetHighDpiMode(HighDpiMode.SystemAware);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetDefaultFont(Ui.Font(14.5f));

        // Never die silently: log unexpected errors next to the config file.
        Application.ThreadException += (_, e) => AppLog.Write("ThreadException", e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => AppLog.Write("UnhandledException", e.ExceptionObject as Exception);

        var minimized = args.Any(a => a.Equals("--minimized", StringComparison.OrdinalIgnoreCase) || a.Equals("-minimized", StringComparison.OrdinalIgnoreCase));
        var controller = new AppController();
        using var form = new MainForm(controller, minimized);

        var shotDir = Environment.GetEnvironmentVariable("MM_SHOT_DIR");
        var shotTheme = Environment.GetEnvironmentVariable("MM_SHOT_THEME");
        var shotLang = Environment.GetEnvironmentVariable("MM_SHOT_LANG");
        if (!string.IsNullOrEmpty(shotDir))
        {
            form.Shown += async (_, _) =>
            {
                // Apply the shot theme and language after the config load, without saving.
                controller.ApplyShotOverrides(shotTheme, shotLang);
                Application.DoEvents();
                await Task.Delay(200);
                Application.DoEvents();
                Directory.CreateDirectory(shotDir);
                var prefix = string.IsNullOrEmpty(shotTheme) ? "" : shotTheme + "-";
                foreach (var page in Enum.GetValues<PageId>())
                {
                    form.Navigate(page, animate: false);
                    Application.DoEvents();
                    await Task.Delay(400);
                    Application.DoEvents();
                    using var bmp = new Bitmap(form.Width, form.Height);
                    form.DrawToBitmap(bmp, new Rectangle(0, 0, form.Width, form.Height));
                    bmp.Save(Path.Combine(shotDir, prefix + page.ToString().ToLowerInvariant() + ".png"));
                    if (page == PageId.Buttons)
                    {
                        var query = Environment.GetEnvironmentVariable("MM_SHOT_QUERY") ?? "";
                        var pal = form.ShowPaletteForScreenshot(query);
                        if (pal != null)
                        {
                            await Task.Delay(500);
                            Application.DoEvents();
                            using var pbmp = new Bitmap(pal.Width, pal.Height);
                            pal.DrawToBitmap(pbmp, new Rectangle(0, 0, pal.Width, pal.Height));
                            pbmp.Save(Path.Combine(shotDir, prefix + "palette.png"));
                            pal.Close();
                            Application.DoEvents();
                        }
                    }
                }
                Environment.Exit(0);
            };
        }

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
                    if (form.IsHandleCreated && !form.IsDisposed)
                        form.BeginInvoke(new Action(() =>
                        {
                            try { form.ShowFromTrayPublic(); }
                            catch (Exception ex) { AppLog.Write("ShowFromTray", ex); }
                        }));
                }
                catch { /* form is closing */ }
            }
        })
        {
            IsBackground = true,
            Name = "MouseMaster.ShowSignal",
        };
        showThread.Start();

        Application.Run(form);
    }
}

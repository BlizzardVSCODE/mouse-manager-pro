using System.Diagnostics;

namespace MouseMaster.Core.Interop;

/// <summary>Reads the process name of the window in front, e.g. "chrome.exe".</summary>
public static class ForegroundApp
{
    public static string? GetProcessName()
    {
        try
        {
            var hwnd = NativeMethods.GetForegroundWindow();
            if (hwnd == IntPtr.Zero) return null;
            NativeMethods.GetWindowThreadProcessId(hwnd, out var pid);
            if (pid == 0) return null;
            using var process = Process.GetProcessById((int)pid);
            var name = process.ProcessName;
            if (string.IsNullOrWhiteSpace(name)) return null;
            return name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name : name + ".exe";
        }
        catch
        {
            return null;
        }
    }
}

/// <summary>Polls the foreground app and raises an event when it changes.</summary>
public sealed class ForegroundWatcher : IDisposable
{
    private readonly System.Threading.Timer _timer;
    private readonly int _intervalMs;
    private string? _last;
    private int _busy;

    public event Action<string?, string?>? Changed;

    public string? Current => _last;

    public ForegroundWatcher(int intervalMs = 250)
    {
        _intervalMs = Math.Max(50, intervalMs);
        _timer = new System.Threading.Timer(_ => Poll(), null, Timeout.Infinite, _intervalMs);
    }

    public void Start()
    {
        _last = ForegroundApp.GetProcessName();
        _timer.Change(0, _intervalMs);
    }

    private void Poll()
    {
        if (Interlocked.Exchange(ref _busy, 1) == 1) return;
        try
        {
            var current = ForegroundApp.GetProcessName();
            if (!string.Equals(current, _last, StringComparison.OrdinalIgnoreCase))
            {
                var old = _last;
                _last = current;
                try { Changed?.Invoke(old, current); } catch { }
            }
        }
        finally
        {
            Interlocked.Exchange(ref _busy, 0);
        }
    }

    public void Dispose() => _timer.Dispose();
}

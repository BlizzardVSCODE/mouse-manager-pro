using System.ComponentModel;
using System.Runtime.InteropServices;
using MouseMaster.Core.Interop;

namespace MouseMaster.Core.Engine;

/// <summary>
/// Temporary global keyboard hook (WH_KEYBOARD_LL) used by the shortcut capture dialog and the macro
/// recorder. It swallows captured keys and ignores injected input so it never records itself.
/// </summary>
public sealed class KeyboardCaptureService : IDisposable
{
    private readonly ManualResetEventSlim _ready = new(false);
    private Thread? _thread;
    private uint _threadId;
    private IntPtr _hook = IntPtr.Zero;
    private NativeMethods.HookProc? _proc;
    private volatile bool _swallow = true;
    private bool _disposed;

    public bool IsRunning { get; private set; }
    public string? LastError { get; private set; }

    /// <summary>Raised on the hook thread for every real key event (vk, isDown).</summary>
    public event Action<int, bool>? KeyEvent;

    /// <summary>When true (default) captured keys do not reach other apps.</summary>
    public bool Swallow
    {
        get => _swallow;
        set => _swallow = value;
    }

    public bool Start(int timeoutMs = 3000)
    {
        if (_thread != null) return IsRunning;
        _ready.Reset();
        LastError = null;
        _thread = new Thread(ThreadMain)
        {
            IsBackground = true,
            Name = "MouseMaster.KeyCapture",
        };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
        _ready.Wait(timeoutMs);
        return IsRunning;
    }

    public void Stop()
    {
        var thread = _thread;
        if (thread == null) return;
        if (_threadId != 0) NativeMethods.PostThreadMessage(_threadId, NativeMethods.WM_QUIT, IntPtr.Zero, IntPtr.Zero);
        thread.Join(2000);
        _thread = null;
        _threadId = 0;
        IsRunning = false;
    }

    private void ThreadMain()
    {
        _threadId = NativeMethods.GetCurrentThreadId();
        try
        {
            _proc = HookCallback;
            _hook = NativeMethods.SetWindowsHookEx(NativeMethods.WH_KEYBOARD_LL, _proc, NativeMethods.GetModuleHandle(null), 0);
            if (_hook == IntPtr.Zero) LastError = new Win32Exception(Marshal.GetLastWin32Error()).Message;
            else IsRunning = true;
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
        }
        _ready.Set();

        if (IsRunning)
        {
            while (NativeMethods.GetMessage(out var msg, IntPtr.Zero, 0, 0) > 0)
            {
                NativeMethods.TranslateMessage(ref msg);
                NativeMethods.DispatchMessage(ref msg);
            }
        }

        if (_hook != IntPtr.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_hook);
            _hook = IntPtr.Zero;
        }
        IsRunning = false;
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode < 0) return NativeMethods.CallNextHookEx(_hook, nCode, wParam, lParam);
        try
        {
            var data = Marshal.PtrToStructure<NativeMethods.KBDLLHOOKSTRUCT>(lParam);
            if ((data.flags & NativeMethods.LLKHF_INJECTED) != 0)
                return NativeMethods.CallNextHookEx(_hook, nCode, wParam, lParam);

            var msg = wParam.ToInt32();
            if (msg is NativeMethods.WM_KEYDOWN or NativeMethods.WM_SYSKEYDOWN)
            {
                KeyEvent?.Invoke((int)data.vkCode, true);
                if (_swallow) return (IntPtr)1;
            }
            else if (msg is NativeMethods.WM_KEYUP or NativeMethods.WM_SYSKEYUP)
            {
                KeyEvent?.Invoke((int)data.vkCode, false);
                if (_swallow) return (IntPtr)1;
            }
        }
        catch
        {
            // never break the keyboard chain
        }
        return NativeMethods.CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Stop();
        _ready.Dispose();
    }
}

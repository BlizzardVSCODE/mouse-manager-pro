using System.ComponentModel;
using System.Runtime.InteropServices;
using MouseMaster.Core.Interop;
using MouseMaster.Core.Models;

namespace MouseMaster.Core.Engine;

/// <summary>
/// Owns a dedicated thread with a message loop that installs the global low-level mouse hook
/// (WH_MOUSE_LL) and a message-only window for Raw Input (buttons 6+ on gaming mice).
/// </summary>
public sealed class HookHost : IDisposable
{
    private readonly IMouseEventSink _sink;
    private readonly bool _processInjected;
    private readonly bool _enableRawInput;
    private readonly ManualResetEventSlim _ready = new(false);

    private Thread? _thread;
    private uint _threadId;
    private IntPtr _hook = IntPtr.Zero;
    private IntPtr _hwnd = IntPtr.Zero;
    private NativeMethods.HookProc? _hookProc;
    private NativeMethods.WndProcDelegate? _wndProc;
    private readonly List<RawDevice> _rawDevices = new();
    private readonly Dictionary<IntPtr, RawDevice> _rawByHandle = new();
    private readonly Dictionary<string, RawDevice> _rawByName = new(StringComparer.OrdinalIgnoreCase);
    private int _rawEvents;
    private int _rawButtonEvents;
    private bool _disposed;

    public bool IsRunning { get; private set; }
    public bool HookInstalled => _hook != IntPtr.Zero && IsRunning;
    public bool RawInputRegistered { get; private set; }
    public int RawDeviceCount => _rawDevices.Count;
    public int RawEventCount => Volatile.Read(ref _rawEvents);
    public int RawButtonEventCount => Volatile.Read(ref _rawButtonEvents);
    public string? LastError { get; private set; }

    /// <summary>Raised for every raw-input button found (button number, isDown). Diagnostics only.</summary>
    public event Action<int, bool>? RawButtonObserved;

    public HookHost(IMouseEventSink sink, bool processInjected = false, bool enableRawInput = true)
    {
        _sink = sink ?? throw new ArgumentNullException(nameof(sink));
        _processInjected = processInjected;
        _enableRawInput = enableRawInput;
    }

    /// <summary>Starts the hook thread. Returns false when Windows refused the hook; see <see cref="LastError"/>.</summary>
    public bool Start(int timeoutMs = 4000)
    {
        if (_thread != null) return IsRunning;
        _ready.Reset();
        LastError = null;
        _thread = new Thread(ThreadMain)
        {
            IsBackground = true,
            Name = "MouseMaster.HookHost",
        };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
        _ready.Wait(timeoutMs);
        if (!IsRunning && string.IsNullOrEmpty(LastError)) LastError = "The hook thread did not start in time.";
        return IsRunning;
    }

    public void Stop()
    {
        var thread = _thread;
        if (thread == null) return;
        if (_threadId != 0)
        {
            NativeMethods.PostThreadMessage(_threadId, NativeMethods.WM_QUIT, IntPtr.Zero, IntPtr.Zero);
        }
        if (!thread.Join(3000))
        {
            // The message loop is stuck; the thread is a background thread and will die with the process.
        }
        _thread = null;
        _threadId = 0;
        IsRunning = false;
    }

    private void ThreadMain()
    {
        _threadId = NativeMethods.GetCurrentThreadId();
        try
        {
            if (_enableRawInput)
            {
                SetupRawInputWindow();
            }

            _hookProc = HookCallback;
            _hook = NativeMethods.SetWindowsHookEx(NativeMethods.WH_MOUSE_LL, _hookProc, NativeMethods.GetModuleHandle(null), 0);
            if (_hook == IntPtr.Zero)
            {
                LastError = "SetWindowsHookEx failed: " + new Win32Exception(Marshal.GetLastWin32Error()).Message;
            }
            else
            {
                IsRunning = true;
            }
        }
        catch (Exception ex)
        {
            LastError ??= ex.Message;
        }

        _ready.Set();

        if (IsRunning)
        {
            while (NativeMethods.GetMessage(out var msg, IntPtr.Zero, 0, 0) > 0)
            {
                if (msg.message == NativeMethods.WM_INPUT)
                {
                    try { HandleRawInput(msg.lParam); } catch { /* raw input must never kill the loop */ }
                    continue;
                }
                NativeMethods.TranslateMessage(ref msg);
                NativeMethods.DispatchMessage(ref msg);
            }
        }

        if (_hook != IntPtr.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_hook);
            _hook = IntPtr.Zero;
        }
        if (RawInputRegistered)
        {
            var remove = new[]
            {
                new NativeMethods.RAWINPUTDEVICE { usUsagePage = 0x01, usUsage = 0x02, dwFlags = NativeMethods.RIDEV_REMOVE, hwndTarget = IntPtr.Zero },
            };
            NativeMethods.RegisterRawInputDevices(remove, 1, (uint)Marshal.SizeOf<NativeMethods.RAWINPUTDEVICE>());
            RawInputRegistered = false;
        }
        if (_hwnd != IntPtr.Zero)
        {
            NativeMethods.DestroyWindow(_hwnd);
            _hwnd = IntPtr.Zero;
        }
        foreach (var d in _rawDevices) d.Dispose();
        _rawDevices.Clear();
        _rawByHandle.Clear();
        _rawByName.Clear();
        IsRunning = false;
    }

    // ------------------------------------------------------------------ hook

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode < 0) return NativeMethods.CallNextHookEx(_hook, nCode, wParam, lParam);

        try
        {
            var msg = wParam.ToInt32();
            var data = Marshal.PtrToStructure<NativeMethods.MSLLHOOKSTRUCT>(lParam);

            // Ignore our own and other injected mouse input. This guarantees the engine never hooks itself.
            var injected = (data.flags & (NativeMethods.LLMHF_INJECTED | NativeMethods.LLMHF_LOWER_IL_INJECTED)) != 0;
            if (injected && !_processInjected)
            {
                return NativeMethods.CallNextHookEx(_hook, nCode, wParam, lParam);
            }

            switch (msg)
            {
                case NativeMethods.WM_XBUTTONDOWN:
                {
                    var button = ((data.mouseData >> 16) & 0xFFFF) == 1 ? ButtonCatalog.X1 : ButtonCatalog.X2;
                    if (_sink.ProcessButton(button, true, MouseEventSource.Hook)) return (IntPtr)1;
                    break;
                }
                case NativeMethods.WM_XBUTTONUP:
                {
                    var button = ((data.mouseData >> 16) & 0xFFFF) == 1 ? ButtonCatalog.X1 : ButtonCatalog.X2;
                    if (_sink.ProcessButton(button, false, MouseEventSource.Hook)) return (IntPtr)1;
                    break;
                }
                case NativeMethods.WM_MBUTTONDOWN:
                    if (_sink.ProcessButton(ButtonCatalog.Middle, true, MouseEventSource.Hook)) return (IntPtr)1;
                    break;
                case NativeMethods.WM_MBUTTONUP:
                    if (_sink.ProcessButton(ButtonCatalog.Middle, false, MouseEventSource.Hook)) return (IntPtr)1;
                    break;
                case NativeMethods.WM_MOUSEWHEEL:
                {
                    var delta = (short)((data.mouseData >> 16) & 0xFFFF);
                    if (delta != 0)
                    {
                        var button = delta > 0 ? ButtonCatalog.WheelUp : ButtonCatalog.WheelDown;
                        if (_sink.ProcessButton(button, true, MouseEventSource.Hook, isWheel: true)) return (IntPtr)1;
                    }
                    break;
                }
                case NativeMethods.WM_MOUSEHWHEEL:
                {
                    var delta = (short)((data.mouseData >> 16) & 0xFFFF);
                    if (delta != 0)
                    {
                        var button = delta > 0 ? ButtonCatalog.TiltRight : ButtonCatalog.TiltLeft;
                        if (_sink.ProcessButton(button, true, MouseEventSource.Hook, isWheel: true)) return (IntPtr)1;
                    }
                    break;
                }
            }
        }
        catch
        {
            // Never let a mapping error break the system mouse input chain.
        }

        return NativeMethods.CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    // ------------------------------------------------------------------ raw input

    private void SetupRawInputWindow()
    {
        var className = "MouseMasterRawInput_" + Environment.ProcessId;
        _wndProc = WndProc;
        var wc = new NativeMethods.WNDCLASSEX
        {
            cbSize = (uint)Marshal.SizeOf<NativeMethods.WNDCLASSEX>(),
            lpfnWndProc = _wndProc,
            hInstance = NativeMethods.GetModuleHandle(null),
            lpszClassName = className,
        };
        NativeMethods.RegisterClassEx(ref wc);
        _hwnd = NativeMethods.CreateWindowEx(0, className, "MouseMasterRawInput", 0, 0, 0, 0, 0, NativeMethods.HWND_MESSAGE, IntPtr.Zero, NativeMethods.GetModuleHandle(null), IntPtr.Zero);
        if (_hwnd == IntPtr.Zero)
        {
            LastError = "Raw Input window could not be created.";
            return;
        }

        // Bluetooth/RDP scenarios make us miss a mouse without INPUTSINK.
        var devices = new List<NativeMethods.RAWINPUTDEVICE>
        {
            new() { usUsagePage = 0x01, usUsage = 0x02, dwFlags = NativeMethods.RIDEV_INPUTSINK, hwndTarget = _hwnd },
        };

        // Extra buttons on gaming mice usually live in vendor-defined or consumer HID collections.
        foreach (var d in EnumerateHidButtonDevices())
        {
            _rawDevices.Add(d);
            _rawByHandle[d.RawHandle] = d;
            if (!string.IsNullOrEmpty(d.DeviceName)) _rawByName[d.DeviceName] = d;

            if (d.UsagePage == 0x01 && d.Usage == 0x02) continue; // already registered above
            devices.Add(new NativeMethods.RAWINPUTDEVICE
            {
                usUsagePage = d.UsagePage,
                usUsage = d.Usage,
                dwFlags = NativeMethods.RIDEV_INPUTSINK,
                hwndTarget = _hwnd,
            });
        }

        var distinct = devices.GroupBy(d => (d.usUsagePage, d.usUsage)).Select(g => g.First()).ToArray();
        RawInputRegistered = NativeMethods.RegisterRawInputDevices(distinct, (uint)distinct.Length, (uint)Marshal.SizeOf<NativeMethods.RAWINPUTDEVICE>());
    }

    private List<RawDevice> EnumerateHidButtonDevices()
    {
        var result = new List<RawDevice>();
        uint count = 0;
        var itemSize = (uint)Marshal.SizeOf<NativeMethods.RAWINPUTDEVICELIST>();
        if (NativeMethods.GetRawInputDeviceList(IntPtr.Zero, ref count, itemSize) != 0 || count == 0)
            return result;

        var buffer = Marshal.AllocHGlobal((int)(count * itemSize));
        try
        {
            var got = NativeMethods.GetRawInputDeviceList(buffer, ref count, itemSize);
            if (got == unchecked((uint)-1)) return result;

            for (var i = 0; i < got; i++)
            {
                var list = Marshal.PtrToStructure<NativeMethods.RAWINPUTDEVICELIST>(buffer + (int)(i * itemSize));
                if (list.dwType != NativeMethods.RIM_TYPEHID) continue;
                var device = TryOpenRawDevice(list.hDevice);
                if (device != null) result.Add(device);
            }
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
        return result;
    }

    private static RawDevice? TryOpenRawDevice(IntPtr rawHandle)
    {
        // Device name
        uint nameSize = 0;
        NativeMethods.GetRawInputDeviceInfo(rawHandle, NativeMethods.RIDI_DEVICENAME, IntPtr.Zero, ref nameSize);
        if (nameSize == 0) return null;
        var namePtr = Marshal.AllocHGlobal((int)(nameSize * 2));
        string name;
        try
        {
            if (NativeMethods.GetRawInputDeviceInfo(rawHandle, NativeMethods.RIDI_DEVICENAME, namePtr, ref nameSize) == unchecked((uint)-1)) return null;
            name = Marshal.PtrToStringUni(namePtr) ?? "";
        }
        finally
        {
            Marshal.FreeHGlobal(namePtr);
        }

        var handle = NativeMethods.CreateFile(name, 0x80000000 /* GENERIC_READ */, 3 /* FILE_SHARE_READ|WRITE */, IntPtr.Zero, 3 /* OPEN_EXISTING */, 0, IntPtr.Zero);
        if (handle == NativeMethods.INVALID_HANDLE_VALUE || handle == IntPtr.Zero) return null;

        try
        {
            uint prepSize = 0;
            NativeMethods.GetRawInputDeviceInfo(rawHandle, NativeMethods.RIDI_PREPARSEDDATA, IntPtr.Zero, ref prepSize);
            if (prepSize == 0) { NativeMethods.CloseHandle(handle); return null; }
            var prep = Marshal.AllocHGlobal((int)prepSize);
            if (NativeMethods.GetRawInputDeviceInfo(rawHandle, NativeMethods.RIDI_PREPARSEDDATA, prep, ref prepSize) == unchecked((uint)-1))
            {
                Marshal.FreeHGlobal(prep);
                NativeMethods.CloseHandle(handle);
                return null;
            }

            if (NativeMethods.HidP_GetCaps(prep, out var caps) != NativeMethods.HIDP_STATUS_SUCCESS)
            {
                Marshal.FreeHGlobal(prep);
                NativeMethods.CloseHandle(handle);
                return null;
            }

            var isMouse = caps.UsagePage == 0x01 && caps.Usage == 0x02;
            var isVendor = caps.UsagePage >= 0xFF00;
            // Only keep collections that can carry mouse buttons: the mouse itself and vendor-defined extras.
            if (!isMouse && !isVendor)
            {
                Marshal.FreeHGlobal(prep);
                NativeMethods.CloseHandle(handle);
                return null;
            }
            if (caps.NumberInputButtonCaps == 0)
            {
                Marshal.FreeHGlobal(prep);
                NativeMethods.CloseHandle(handle);
                return null;
            }

            return new RawDevice
            {
                RawHandle = rawHandle,
                Handle = handle,
                Preparsed = prep,
                Caps = caps,
                DeviceName = name,
                UsagePage = caps.UsagePage,
                Usage = caps.Usage,
                IsMouse = isMouse,
            };
        }
        catch
        {
            NativeMethods.CloseHandle(handle);
            return null;
        }
    }

    private IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        if (msg == NativeMethods.WM_INPUT)
        {
            try { HandleRawInput(lParam); } catch { }
            return IntPtr.Zero;
        }
        return NativeMethods.DefWindowProc(hWnd, msg, wParam, lParam);
    }

    private void HandleRawInput(IntPtr hRawInput)
    {
        uint size = 0;
        var headerSize = (uint)Marshal.SizeOf<NativeMethods.RAWINPUTHEADER>();
        if (NativeMethods.GetRawInputData(hRawInput, NativeMethods.RID_INPUT, IntPtr.Zero, ref size, headerSize) != 0 || size == 0) return;

        Interlocked.Increment(ref _rawEvents);
        var buffer = Marshal.AllocHGlobal((int)size);
        try
        {
            if (NativeMethods.GetRawInputData(hRawInput, NativeMethods.RID_INPUT, buffer, ref size, headerSize) != size) return;
            var header = Marshal.PtrToStructure<NativeMethods.RAWINPUTHEADER>(buffer);
            if (header.dwType != NativeMethods.RIM_TYPEHID) return;

            var hidOffset = Marshal.SizeOf<NativeMethods.RAWINPUTHEADER>() + Marshal.SizeOf<NativeMethods.RAWHID>();
            if (size < hidOffset) return;

            var sizeHid = (uint)Marshal.ReadInt32(buffer, Marshal.SizeOf<NativeMethods.RAWINPUTHEADER>());
            var countHid = (uint)Marshal.ReadInt32(buffer, Marshal.SizeOf<NativeMethods.RAWINPUTHEADER>() + 4);
            var reportLength = (int)(sizeHid * countHid);
            if (reportLength <= 0 || hidOffset + reportLength > size) return;

            if (!_rawByHandle.TryGetValue(header.hDevice, out var device))
            {
                // Some drivers hand out a new handle value; resolve by name once.
                uint nameSize = 0;
                NativeMethods.GetRawInputDeviceInfo(header.hDevice, NativeMethods.RIDI_DEVICENAME, IntPtr.Zero, ref nameSize);
                if (nameSize == 0) return;
                var namePtr = Marshal.AllocHGlobal((int)(nameSize * 2));
                try
                {
                    var n = nameSize;
                    if (NativeMethods.GetRawInputDeviceInfo(header.hDevice, NativeMethods.RIDI_DEVICENAME, namePtr, ref n) == unchecked((uint)-1)) return;
                    var name = Marshal.PtrToStringUni(namePtr) ?? "";
                    if (!_rawByName.TryGetValue(name, out device)) return;
                }
                finally { Marshal.FreeHGlobal(namePtr); }
            }

            var usages = new ushort[128];
            var usageLength = (uint)usages.Length;
            var status = NativeMethods.HidP_GetUsages(NativeMethods.HidP_Input, NativeMethods.HID_USAGE_PAGE_BUTTON, 0, usages, ref usageLength, device.Preparsed, buffer + hidOffset, (uint)reportLength);
            if (status != NativeMethods.HIDP_STATUS_SUCCESS) return;

            var current = new HashSet<int>();
            for (var i = 0; i < usageLength && i < usages.Length; i++)
            {
                var button = MapUsageToButton(device, usages[i]);
                if (button > 0) current.Add(button);
            }

            foreach (var button in current)
            {
                if (device.Pressed.Add(button))
                {
                    Interlocked.Increment(ref _rawButtonEvents);
                    RawButtonObserved?.Invoke(button, true);
                    _sink.ProcessButton(button, true, MouseEventSource.Raw);
                }
            }

            foreach (var button in device.Pressed.Where(b => !current.Contains(b)).ToList())
            {
                device.Pressed.Remove(button);
                Interlocked.Increment(ref _rawButtonEvents);
                RawButtonObserved?.Invoke(button, false);
                _sink.ProcessButton(button, false, MouseEventSource.Raw);
            }
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static int MapUsageToButton(RawDevice device, int usage)
    {
        if (usage <= 0) return 0;
        int button;
        if (device.IsMouse)
        {
            // Usage 1..5 = left, right, middle, XButton1, XButton2. From 6 on they are extra buttons.
            if (usage < ButtonCatalog.FirstRaw) return 0;
            button = usage;
        }
        else
        {
            // Vendor-defined collection: its button usages start at 1 for the first extra button.
            button = ButtonCatalog.FirstRaw + usage - 1;
        }
        return button <= ButtonCatalog.LastRaw ? button : 0;
    }

    private sealed class RawDevice : IDisposable
    {
        public IntPtr RawHandle;
        public IntPtr Handle;
        public IntPtr Preparsed;
        public NativeMethods.HIDP_CAPS Caps;
        public string DeviceName = "";
        public ushort UsagePage;
        public ushort Usage;
        public bool IsMouse;
        public readonly HashSet<int> Pressed = new();

        public void Dispose()
        {
            if (Preparsed != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(Preparsed);
                Preparsed = IntPtr.Zero;
            }
            if (Handle != IntPtr.Zero && Handle != NativeMethods.INVALID_HANDLE_VALUE)
            {
                NativeMethods.CloseHandle(Handle);
                Handle = IntPtr.Zero;
            }
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Stop();
        _ready.Dispose();
    }
}

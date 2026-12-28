using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Text.Json;
using MouseMaster.Core.Engine;
using MouseMaster.Core.Interop;
using MouseMaster.Core.Keys;
using MouseMaster.Core.Models;

namespace MouseMaster.IntegrationTests;

/// <summary>
/// Automated run of the real Win32 path: WH_MOUSE_LL hook -> MouseMasterEngine -> SendInput keys,
/// observed by a separate low-level keyboard hook. Uses injected mouse input, so the hook host is
/// started with processInjected: true for this test only.
/// Run: dotnet run --project tests/MouseMaster.IntegrationTests -- --json docs/test-results/integration-results.json
/// </summary>
internal static class Program
{
    private static readonly List<Result> Results = new();
    private static TestKeyHook _keyHook = null!;
    private static MouseMasterEngine _engine = null!;
    private static HookHost _host = null!;
    private static Profile _profile = null!;
    private static bool _providerEnabled = true;
    private static int _rawButtonEvents;

    private sealed record Result(string Name, bool Passed, string Detail);

    private static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.WriteLine("MouseMaster integration tests (real hook + SendInput path)");
        Console.WriteLine($"OS: {Environment.OSVersion.VersionString} · 64-bit: {Environment.Is64BitProcess}");

        string? jsonPath = null;
        for (var i = 0; i < args.Length - 1; i++) if (args[i] == "--json") jsonPath = args[i + 1];

        _keyHook = new TestKeyHook();
        if (!_keyHook.Start())
        {
            Console.WriteLine("FATAL: keyboard observation hook could not start: " + _keyHook.LastError);
            return 2;
        }

        _profile = new Profile { Id = "it", Name = "Integration" };
        _profile.SetAction(4, ButtonAction.Combo("Ctrl+Alt+F9"));
        _profile.SetAction(5, ButtonAction.Disabled());
        _profile.SetAction(3, ButtonAction.Sequence(new[] { "F13", "F14", "F15" }));
        _profile.SetAction(ButtonCatalog.WheelUp, ButtonAction.Sequence(new[] { "F16" }));

        _engine = new MouseMasterEngine(new SendInputKeySender(), () => _providerEnabled ? _profile : null);
        _host = new HookHost(_engine, processInjected: true, enableRawInput: true);
        _host.RawButtonObserved += (_, _) => Interlocked.Increment(ref _rawButtonEvents);

        await Run("1. Hook host installs WH_MOUSE_LL", TestHookInstalls);
        await Run("2. Held combo: button down sends keys down, button up sends keys up", TestHoldCombo);
        await Run("3. Disabled button is swallowed and sends nothing", TestDisabled);
        await Run("4. Sequence taps keys in order", TestSequence);
        await Run("5. ReleaseAll releases held keys (no stuck keys)", TestReleaseAll);
        await Run("6. Engine off: button passes through and sends nothing", TestPassThrough);
        await Run("7. Scroll wheel notch triggers a mapped sequence", TestWheel);
        await Run("8. Raw Input registration status", TestRawInputStatus);
        await Run("9. Hook host stop and restart", TestRestart);

        _host.Dispose();
        _engine.Dispose();
        _keyHook.Dispose();

        var passed = Results.Count(r => r.Passed);
        Console.WriteLine();
        Console.WriteLine($"Integration result: {passed}/{Results.Count} passed");
        foreach (var r in Results) Console.WriteLine($"  [{(r.Passed ? "PASS" : "FAIL")}] {r.Name} - {r.Detail}");

        if (!string.IsNullOrWhiteSpace(jsonPath))
        {
            var full = Path.GetFullPath(jsonPath);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            var payload = new
            {
                suite = "MouseMaster.IntegrationTests",
                timestampUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                os = Environment.OSVersion.VersionString,
                hookHost = "WH_MOUSE_LL + Raw Input",
                sender = "SendInput",
                total = Results.Count,
                passed,
                failed = Results.Count - passed,
                results = Results.Select(r => new { name = r.Name, passed = r.Passed, detail = r.Detail }),
            };
            File.WriteAllText(full, JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true }));
        }
        return passed == Results.Count ? 0 : 1;
    }

    private static async Task Run(string name, Func<Task<string>> test)
    {
        Console.Write(name + " ... ");
        try
        {
            var detail = await test();
            Results.Add(new Result(name, true, detail));
            Console.WriteLine("PASS (" + detail + ")");
        }
        catch (Exception ex)
        {
            Results.Add(new Result(name, false, ex.Message));
            Console.WriteLine("FAIL (" + ex.Message + ")");
        }
        finally
        {
            await _keyHook.SettleAsync(250);
            _keyHook.Clear();
        }
    }

    /// <summary>Windows maps generic Ctrl/Alt/Shift to their left/right virtual keys for injected scan codes.</summary>
    private static int Normalize(int vk) => vk switch
    {
        0xA2 or 0xA3 => 0x11,
        0xA4 or 0xA5 => 0x12,
        0xA0 or 0xA1 => 0x10,
        _ => vk,
    };

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    private static async Task<string> TestHookInstalls()
    {
        var ok = _host.Start();
        Assert(ok, "Start() returned false: " + _host.LastError);
        Assert(_host.HookInstalled, "HookInstalled was false");
        return "hook installed" + (_host.RawInputRegistered ? $", raw input on ({_host.RawDeviceCount} HID device(s))" : ", raw input not registered");
    }

    private static async Task<string> TestHoldCombo()
    {
        _providerEnabled = true;
        _keyHook.Clear();
        SendMouse(NativeMethods.MOUSEEVENTF_XDOWN, NativeMethods.XBUTTON1); // XButton1 down (injected)
        await _keyHook.WaitForAsync(3, 1500);
        await _keyHook.SettleAsync(120);
        var downs = _keyHook.Events.ToList();
        SendMouse(NativeMethods.MOUSEEVENTF_XUP, NativeMethods.XBUTTON1);
        await _keyHook.WaitForAsync(6, 1500);
        await _keyHook.SettleAsync(120);
        var all = _keyHook.Events.ToList();
        var downKeys = downs.Where(e => e.IsDown).Select(e => Normalize(e.Vk)).ToArray();
        var upKeys = all.Where(e => !e.IsDown).Select(e => Normalize(e.Vk)).ToArray();
        var raw = string.Join(",", all.Select(e => e.Vk.ToString("X2") + (e.IsDown ? "v" : "^")));
        Assert(downKeys.SequenceEqual(new[] { 0x11, 0x12, 0x78 }), "unexpected key-down order: " + string.Join(",", downKeys.Select(k => k.ToString("X2"))) + " | all: " + raw);
        Assert(upKeys.SequenceEqual(new[] { 0x78, 0x12, 0x11 }), "unexpected key-up order: " + string.Join(",", upKeys.Select(k => k.ToString("X2"))) + " | all: " + raw);
        Assert(all.All(e => e.Injected), "engine keys were not marked injected");
        return "Ctrl+Alt+F9 down then up in reverse";
    }

    private static async Task<string> TestDisabled()
    {
        _providerEnabled = true;
        _keyHook.Clear();
        SendMouse(NativeMethods.MOUSEEVENTF_XDOWN, NativeMethods.XBUTTON2);
        await Task.Delay(200);
        SendMouse(NativeMethods.MOUSEEVENTF_XUP, NativeMethods.XBUTTON2);
        await Task.Delay(100);
        Assert(_keyHook.Events.Count == 0, "expected no key events, got " + _keyHook.Events.Count);
        return "no keys sent";
    }

    private static async Task<string> TestSequence()
    {
        _providerEnabled = true;
        _keyHook.Clear();
        SendMouse(NativeMethods.MOUSEEVENTF_MIDDLEDOWN, 0);
        SendMouse(NativeMethods.MOUSEEVENTF_MIDDLEUP, 0);
        var events = await _keyHook.WaitForAsync(6, 2500);
        var expected = new[] { 0x7C, 0x7C, 0x7D, 0x7D, 0x7E, 0x7E }; // F13 down/up, F14 down/up, F15 down/up
        var actual = events.Take(6).Select(e => e.Vk).ToArray();
        Assert(actual.SequenceEqual(expected), "unexpected sequence: " + string.Join(",", actual.Select(k => k.ToString("X2"))));
        return "F13 → F14 → F15";
    }

    private static async Task<string> TestReleaseAll()
    {
        _providerEnabled = true;
        _keyHook.Clear();
        SendMouse(NativeMethods.MOUSEEVENTF_XDOWN, NativeMethods.XBUTTON1);
        await _keyHook.WaitForAsync(3, 1500);
        _engine.ReleaseAll();
        await _keyHook.WaitForAsync(6, 1500);
        await _keyHook.SettleAsync(150);
        SendMouse(NativeMethods.MOUSEEVENTF_XUP, NativeMethods.XBUTTON1);
        await _keyHook.SettleAsync(200);
        var events = _keyHook.Events.ToList();
        var raw = string.Join(",", events.Select(e => e.Vk.ToString("X2") + (e.IsDown ? "v" : "^")));
        var ups = events.Count(e => !e.IsDown);
        Assert(ups == 3, "expected exactly 3 key-up events, got " + ups + " | all: " + raw);
        Assert(events.Where(e => !e.IsDown).Select(e => Normalize(e.Vk)).SequenceEqual(new[] { 0x78, 0x12, 0x11 }), "wrong release order: " + raw);
        return "3 keys released once";
    }

    private static async Task<string> TestPassThrough()
    {
        _providerEnabled = false;
        _keyHook.Clear();
        SendMouse(NativeMethods.MOUSEEVENTF_XDOWN, NativeMethods.XBUTTON1);
        await Task.Delay(150);
        SendMouse(NativeMethods.MOUSEEVENTF_XUP, NativeMethods.XBUTTON1);
        await Task.Delay(100);
        _providerEnabled = true;
        Assert(_keyHook.Events.Count == 0, "expected no key events while off");
        return "no keys sent";
    }

    private static async Task<string> TestWheel()
    {
        _providerEnabled = true;
        _keyHook.Clear();
        SendMouse(NativeMethods.MOUSEEVENTF_WHEEL, 120u << 16);
        var events = await _keyHook.WaitForAsync(2, 2000);
        Assert(events[0].Vk == 0x7F && events[0].IsDown && events[1].Vk == 0x7F && !events[1].IsDown, "unexpected wheel keys: " + string.Join(",", events.Select(e => e.Vk.ToString("X2") + (e.IsDown ? "v" : "^"))));
        return "F16 tapped";
    }

    private static Task<string> TestRawInputStatus()
    {
        return Task.FromResult($"registered={_host.RawInputRegistered}, hid button devices={_host.RawDeviceCount}, raw buttons observed={_rawButtonEvents}");
    }

    private static async Task<string> TestRestart()
    {
        _host.Stop();
        Assert(!_host.IsRunning, "hook host still running after Stop");
        var ok = _host.Start();
        Assert(ok, "restart failed: " + _host.LastError);
        _keyHook.Clear();
        SendMouse(NativeMethods.MOUSEEVENTF_XDOWN, NativeMethods.XBUTTON1);
        var downs = await _keyHook.WaitForAsync(3, 1500);
        SendMouse(NativeMethods.MOUSEEVENTF_XUP, NativeMethods.XBUTTON1);
        await _keyHook.WaitForAsync(6, 1500);
        Assert(downs.Count(e => e.IsDown) == 3, "hook did not fire after restart");
        return "hook reinstalled and working";
    }

    private static void SendMouse(uint flags, uint mouseData)
    {
        var input = new NativeMethods.INPUT
        {
            type = NativeMethods.INPUT_MOUSE,
            U = new NativeMethods.InputUnion
            {
                mi = new NativeMethods.MOUSEINPUT
                {
                    mouseData = mouseData,
                    dwFlags = flags,
                    dwExtraInfo = 0x4D4D5445,
                },
            },
        };
        NativeMethods.SendInput(1, ref input, Marshal.SizeOf<NativeMethods.INPUT>());
    }
}

/// <summary>
/// Low-level keyboard hook that records injected key events (what MouseMaster sends with SendInput).
/// Real keyboard input by the person at the PC is ignored so it cannot disturb the test.
/// </summary>
internal sealed class TestKeyHook : IDisposable
{
    public readonly record struct KeyEvent(int Vk, bool IsDown, bool Injected);

    private readonly ConcurrentQueue<KeyEvent> _events = new();
    private readonly ManualResetEventSlim _ready = new(false);
    private Thread? _thread;
    private uint _threadId;
    private IntPtr _hook;
    private NativeMethods.HookProc? _proc;

    public IReadOnlyList<KeyEvent> Events => _events.ToArray();
    public string? LastError { get; private set; }

    public void Clear()
    {
        while (_events.TryDequeue(out _)) { }
    }

    public bool Start()
    {
        _thread = new Thread(ThreadMain) { IsBackground = true, Name = "TestKeyHook" };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
        _ready.Wait(3000);
        return _hook != IntPtr.Zero;
    }

    private void ThreadMain()
    {
        _threadId = NativeMethods.GetCurrentThreadId();
        _proc = Callback;
        _hook = NativeMethods.SetWindowsHookEx(NativeMethods.WH_KEYBOARD_LL, _proc, NativeMethods.GetModuleHandle(null), 0);
        if (_hook == IntPtr.Zero) LastError = new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error()).Message;
        _ready.Set();
        if (_hook == IntPtr.Zero) return;
        while (NativeMethods.GetMessage(out var msg, IntPtr.Zero, 0, 0) > 0)
        {
            NativeMethods.TranslateMessage(ref msg);
            NativeMethods.DispatchMessage(ref msg);
        }
        NativeMethods.UnhookWindowsHookEx(_hook);
    }

    private IntPtr Callback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var data = Marshal.PtrToStructure<NativeMethods.KBDLLHOOKSTRUCT>(lParam);
            var msg = wParam.ToInt32();
            var injected = (data.flags & NativeMethods.LLKHF_INJECTED) != 0;
            if (!injected) return NativeMethods.CallNextHookEx(_hook, nCode, wParam, lParam);
            if (msg is NativeMethods.WM_KEYDOWN or NativeMethods.WM_SYSKEYDOWN)
                _events.Enqueue(new KeyEvent((int)data.vkCode, true, injected));
            else if (msg is NativeMethods.WM_KEYUP or NativeMethods.WM_SYSKEYUP)
                _events.Enqueue(new KeyEvent((int)data.vkCode, false, injected));
        }
        return NativeMethods.CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    /// <summary>Waits until no new key event arrives for <paramref name="quietMs"/> milliseconds.</summary>
    public async Task SettleAsync(int quietMs)
    {
        var lastCount = Events.Count;
        var stableSince = Environment.TickCount64;
        while (Environment.TickCount64 - stableSince < quietMs)
        {
            await Task.Delay(15);
            var now = Events.Count;
            if (now != lastCount)
            {
                lastCount = now;
                stableSince = Environment.TickCount64;
            }
        }
    }

    public async Task<List<KeyEvent>> WaitForAsync(int count, int timeoutMs)
    {
        var start = Environment.TickCount64;
        while (Events.Count < count)
        {
            if (Environment.TickCount64 - start > timeoutMs)
                throw new Exception($"timeout: expected {count} key events, saw {Events.Count} ({string.Join(",", Events.Select(e => e.Vk.ToString("X2") + (e.IsDown ? "v" : "^")))})");
            await Task.Delay(10);
        }
        return Events.Take(count).ToList();
    }

    public void Dispose()
    {
        if (_threadId != 0) NativeMethods.PostThreadMessage(_threadId, NativeMethods.WM_QUIT, IntPtr.Zero, IntPtr.Zero);
        _thread?.Join(2000);
    }
}

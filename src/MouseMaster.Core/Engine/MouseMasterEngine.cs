using MouseMaster.Core.Keys;
using MouseMaster.Core.Models;

namespace MouseMaster.Core.Engine;

public enum MouseEventSource
{
    Hook,
    Raw,
    Synthetic,
}

/// <summary>One observed mouse button event, used by the test page and the log.</summary>
public sealed record ButtonEventInfo(
    int Button,
    bool IsDown,
    MouseEventSource Source,
    bool Handled,
    string ActionSummary,
    string SentKeys,
    DateTime TimestampUtc,
    string? Note = null);

/// <summary>One key injection performed by the engine.</summary>
public sealed record KeyActivityInfo(int Button, string Keys, string Phase, MouseEventSource Source, DateTime TimestampUtc);

/// <summary>Implemented by the engine so the hook host can hand over mouse events and get a swallow decision.</summary>
public interface IMouseEventSink
{
    bool ProcessButton(int button, bool isDown, MouseEventSource source, bool isWheel = false);
}

/// <summary>
/// The mapping brain. It is independent of the Win32 hook so it can be unit tested:
/// the hook host calls <see cref="ProcessButton"/>, which decides whether to swallow the event
/// and sends the mapped keys through <see cref="IInputSender"/>.
/// </summary>
public sealed class MouseMasterEngine : IMouseEventSink, IDisposable
{
    private const int MacroKeyHoldMs = 12;
    private const int HoldRepeatDelayMs = 350;
    private const int HoldRepeatIntervalMs = 55;

    private readonly IInputSender _sender;
    private readonly IActionLauncher _launcher;
    private readonly Func<Profile?> _profileProvider;
    private readonly Func<bool> _repeatWhileHeld;
    private readonly object _gate = new();

    private sealed class HeldState
    {
        public KeyCombo Combo;
        public CancellationTokenSource? RepeatCts;
    }

    private readonly Dictionary<int, HeldState> _held = new();
    private readonly Dictionary<int, CancellationTokenSource> _running = new();
    private readonly HashSet<int> _swallowed = new();
    private bool _disposed;

    public event Action<ButtonEventInfo>? ButtonEvent;
    public event Action<KeyActivityInfo>? KeyActivity;

    public MouseMasterEngine(IInputSender sender, Func<Profile?> profileProvider, Func<bool>? repeatWhileHeld = null, IActionLauncher? launcher = null)
    {
        _sender = sender ?? throw new ArgumentNullException(nameof(sender));
        _launcher = launcher ?? new SystemActionLauncher();
        _profileProvider = profileProvider ?? (() => null);
        _repeatWhileHeld = repeatWhileHeld ?? (() => false);
    }

    /// <summary>Returns true when the mouse event must be swallowed (not passed to Windows).</summary>
    public bool ProcessButton(int button, bool isDown, MouseEventSource source, bool isWheel = false)
    {
        var handled = false;
        var events = new List<ButtonEventInfo>(1);
        KeyCombo? sendDown = null;
        KeyCombo? sendUp = null;
        KeyCombo? tapCombo = null;
        ButtonAction? launch = null;

        lock (_gate)
        {
            if (_disposed)
            {
                return false;
            }

            if (isDown)
            {
                var profile = _profileProvider();
                var action = profile?.ActionFor(button) ?? ButtonAction.None();
                var now = DateTime.UtcNow;

                switch (action.Kind)
                {
                    case ActionKind.None:
                        handled = false;
                        events.Add(new ButtonEventInfo(button, true, source, false, "", "", now, "passthrough"));
                        break;

                    case ActionKind.Disabled:
                        handled = true;
                        _swallowed.Add(button);
                        events.Add(new ButtonEventInfo(button, true, source, true, "Disabled", "", now));
                        break;

                    case ActionKind.Combo:
                        handled = true;
                        _swallowed.Add(button);
                        if (!KeyCombo.TryParse(action.Keys, out var combo, out var error))
                        {
                            events.Add(new ButtonEventInfo(button, true, source, true, action.Summarize(), "", now, error));
                            break;
                        }

                        if (action.Hold && !isWheel)
                        {
                            // A repeated down event while the button is already held must not send anything else.
                            if (!_held.ContainsKey(button))
                            {
                                var state = new HeldState { Combo = combo };
                                if (_repeatWhileHeld())
                                {
                                    state.RepeatCts = new CancellationTokenSource();
                                    StartHoldRepeat(button, combo, state.RepeatCts.Token, source);
                                }
                                _held[button] = state;
                                sendDown = combo;
                            }
                        }
                        else
                        {
                            tapCombo = combo;
                        }
                        events.Add(new ButtonEventInfo(button, true, source, true, action.Summarize(), combo.ToDisplayString(), now));
                        break;

                    case ActionKind.Sequence:
                    case ActionKind.Macro:
                        // Validate before running so an imported or edited config cannot start a runaway macro.
                        if (ActionValidator.Validate(action).Count > 0)
                        {
                            events.Add(new ButtonEventInfo(button, true, source, false, action.Summarize(), "", now, "invalid action"));
                            break;
                        }
                        handled = true;
                        _swallowed.Add(button);
                        StartSteps(button, action, source);
                        events.Add(new ButtonEventInfo(button, true, source, true, action.Summarize(), action.Summarize(), now));
                        break;

                    case ActionKind.TypeText:
                    case ActionKind.OpenProgram:
                    case ActionKind.OpenFolder:
                    case ActionKind.OpenUrl:
                    case ActionKind.LockPc:
                        if (ActionValidator.Validate(action).Count > 0)
                        {
                            events.Add(new ButtonEventInfo(button, true, source, false, action.Summarize(), "", now, "invalid action"));
                            break;
                        }
                        handled = true;
                        _swallowed.Add(button);
                        launch = action.Clone();
                        events.Add(new ButtonEventInfo(button, true, source, true, action.Summarize(), action.Summarize(), now));
                        break;
                }
            }
            else
            {
                var now = DateTime.UtcNow;
                var wasSwallowed = _swallowed.Remove(button);
                var hadHeld = _held.Remove(button, out var held);
                handled = wasSwallowed || hadHeld;

                if (hadHeld && held != null)
                {
                    try { held.RepeatCts?.Cancel(); } catch { /* already gone */ }
                    held.RepeatCts?.Dispose();
                    sendUp = held.Combo;
                    events.Add(new ButtonEventInfo(button, false, source, true, "release", held.Combo.ToDisplayString(), now));
                }
                else if (handled)
                {
                    events.Add(new ButtonEventInfo(button, false, source, true, "", "", now));
                }
                else
                {
                    events.Add(new ButtonEventInfo(button, false, source, false, "", "", now, "passthrough"));
                }
            }
        }

        // Key injection happens outside the lock so a slow SendInput never blocks the state.
        if (sendDown is { } down) SafeSend(() => { _sender.KeyDown(down); RaiseKey(button, down.ToDisplayString(), "down", source); });
        if (sendUp is { } up) SafeSend(() => { _sender.KeyUp(up); RaiseKey(button, up.ToDisplayString(), "up", source); });
        if (tapCombo is { } tap) StartTap(button, tap, source);
        if (launch is { } run) StartLaunch(button, run, source);

        foreach (var info in events) RaiseButton(info);
        return handled;
    }

    private static void SafeSend(Action action)
    {
        try { action(); }
        catch { /* input can fail when the desktop is locked; never crash the hook */ }
    }

    private void StartTap(int button, KeyCombo combo, MouseEventSource source)
    {
        Task.Run(() =>
        {
            SafeSend(() =>
            {
                _sender.Tap(combo);
                RaiseKey(button, combo.ToDisplayString(), "tap", source);
            });
        });
    }

    private void StartLaunch(int button, ButtonAction action, MouseEventSource source)
    {
        Task.Run(() =>
        {
            SafeSend(() =>
            {
                switch (action.Kind)
                {
                    case ActionKind.TypeText: _launcher.TypeText(action.Target); break;
                    case ActionKind.OpenProgram: _launcher.OpenProgram(action.Target, action.Arguments); break;
                    case ActionKind.OpenFolder: _launcher.OpenFolder(action.Target); break;
                    case ActionKind.OpenUrl: _launcher.OpenUrl(action.Target); break;
                    case ActionKind.LockPc: _launcher.LockPc(); break;
                }
                RaiseKey(button, action.Summarize(), "action", source);
            });
        });
    }

    private void StartSteps(int button, ButtonAction action, MouseEventSource source)
    {
        var cts = new CancellationTokenSource();
        lock (_gate)
        {
            if (_running.TryGetValue(button, out var old))
            {
                try { old.Cancel(); } catch { /* ignore */ }
            }
            _running[button] = cts;
        }

        var steps = (action.Steps ?? new List<MacroStep>()).Where(s => s != null).Select(s => s.Clone()).ToList();
        var repeat = Math.Clamp(action.Repeat, 1, 100);
        var token = cts.Token;

        Task.Run(async () =>
        {
            try
            {
                for (var r = 0; r < repeat; r++)
                {
                    foreach (var step in steps)
                    {
                        if (token.IsCancellationRequested) return;
                        if (step == null) continue;
                        if (step.IsDelay)
                        {
                            if (step.DelayMs > 0) await Task.Delay(step.DelayMs, token).ConfigureAwait(false);
                            continue;
                        }
                        if (!KeyCombo.TryParse(step.Keys, out var combo, out _)) continue;
                        _sender.Tap(combo);
                        RaiseKey(button, combo.ToDisplayString(), "tap", source);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // A new press of the same button or ReleaseAll stopped the sequence.
            }
            catch
            {
                // Never let a background failure escape.
            }
            finally
            {
                lock (_gate)
                {
                    if (_running.TryGetValue(button, out var current) && ReferenceEquals(current, cts))
                        _running.Remove(button);
                }
                cts.Dispose();
            }
        });
    }

    private void StartHoldRepeat(int button, KeyCombo combo, CancellationToken token, MouseEventSource source)
    {
        Task.Run(async () =>
        {
            try
            {
                await Task.Delay(HoldRepeatDelayMs, token).ConfigureAwait(false);
                while (!token.IsCancellationRequested)
                {
                    SafeSend(() =>
                    {
                        _sender.KeyDown(combo);
                        RaiseKey(button, combo.ToDisplayString(), "repeat", source);
                    });
                    await Task.Delay(HoldRepeatIntervalMs, token).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) { }
            catch { }
        });
    }

    /// <summary>Releases every held key and stops every running sequence. Call on pause, profile change and exit.</summary>
    public void ReleaseAll()
    {
        List<KeyCombo> toRelease;
        List<CancellationTokenSource> toCancel;
        lock (_gate)
        {
            toRelease = _held.Values.Select(h => h.Combo).ToList();
            foreach (var h in _held.Values)
            {
                try { h.RepeatCts?.Cancel(); } catch { }
                h.RepeatCts?.Dispose();
            }
            _held.Clear();
            toCancel = _running.Values.ToList();
            _running.Clear();
            _swallowed.Clear();
        }

        foreach (var cts in toCancel)
        {
            try { cts.Cancel(); } catch { }
        }

        foreach (var combo in toRelease)
        {
            SafeSend(() =>
            {
                _sender.KeyUp(combo);
                KeyActivity?.Invoke(new KeyActivityInfo(0, combo.ToDisplayString(), "release-all", MouseEventSource.Synthetic, DateTime.UtcNow));
            });
        }
    }

    private void RaiseButton(ButtonEventInfo info)
    {
        try { ButtonEvent?.Invoke(info); } catch { /* a subscriber must never break the hook */ }
    }

    private void RaiseKey(int button, string keys, string phase, MouseEventSource source)
    {
        try { KeyActivity?.Invoke(new KeyActivityInfo(button, keys, phase, source, DateTime.UtcNow)); } catch { }
    }

    public void Dispose()
    {
        if (_disposed) return;
        ReleaseAll();
        _disposed = true;
    }
}

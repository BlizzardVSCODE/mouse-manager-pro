using MouseMaster.Core.Keys;
using MouseMaster.Core.Models;

namespace MouseMaster.Core.Macros;

/// <summary>
/// Turns a stream of keyboard events (vk, down/up, time in ms) into macro steps.
/// Held keys become one combo step; gaps longer than <see cref="DelayThresholdMs"/> become delay steps.
/// Pure logic, no hooks, so it can be unit tested.
/// </summary>
public sealed class MacroRecorder
{
    private readonly List<int> _downOrder = new();
    private readonly List<int> _chord = new();
    private double _lastReleaseTime = -1;
    private double _firstPressTime = -1;
    private bool _anyPress;
    private bool _started;

    public int DelayThresholdMs { get; set; } = 350;

    public bool IsRecording => _started;
    public List<MacroStep> Steps { get; } = new();
    public int CurrentPressedCount => _downOrder.Count;

    public void Start(int delayThresholdMs = 350)
    {
        Steps.Clear();
        _downOrder.Clear();
        _chord.Clear();
        _lastReleaseTime = -1;
        _firstPressTime = -1;
        _anyPress = false;
        DelayThresholdMs = Math.Max(50, delayThresholdMs);
        _started = true;
    }

    /// <summary>Feed one key event. Time is any monotonic millisecond clock.</summary>
    public void KeyEvent(int virtualKey, bool isDown, double timeMs)
    {
        if (!_started) return;
        if (KeyCatalog.IsModifierVirtualKey(virtualKey) && !isDown && _downOrder.Count == 0) return;

        if (isDown)
        {
            if (_downOrder.Contains(virtualKey)) return; // auto-repeat, ignore

            if (_downOrder.Count == 0)
            {
                // First key of a new chord: insert a delay if the user waited.
                if (_anyPress && _lastReleaseTime >= 0)
                {
                    var gap = timeMs - _lastReleaseTime;
                    if (gap >= DelayThresholdMs) Steps.Add(MacroStep.Delay((int)Math.Round(gap / 10.0) * 10));
                }
                _firstPressTime = timeMs;
                _anyPress = true;
                _chord.Clear();
            }
            _downOrder.Add(virtualKey);
            _chord.Add(virtualKey);
        }
        else
        {
            if (!_downOrder.Remove(virtualKey)) return;
            if (_downOrder.Count == 0)
            {
                EmitChord();
                _chord.Clear();
                _lastReleaseTime = timeMs;
            }
        }
    }

    /// <summary>Stops recording, flushes a chord that is still held and returns the steps.</summary>
    public List<MacroStep> Finish()
    {
        if (!_started) return Steps.Select(s => s.Clone()).ToList();
        if (_downOrder.Count > 0)
        {
            EmitChord();
            _downOrder.Clear();
        }
        _started = false;
        return Steps.Select(s => s.Clone()).ToList();
    }

    private void EmitChord()
    {
        var modifiers = KeyModifiers.None;
        var mains = new List<int>();
        foreach (var vk in _chord)
        {
            var mod = KeyCatalog.ModifierForVirtualKey(vk);
            if (mod != KeyModifiers.None) modifiers |= mod;
            else mains.Add(vk);
        }

        // A chord of modifiers only (for example tapping Shift) has no main key, so skip it.
        if (mains.Count == 0) return;

        if (mains.Count == 1)
        {
            var combo = new KeyCombo(modifiers, mains[0], KeyCatalog.NameFromVirtualKey(mains[0]));
            Steps.Add(MacroStep.Key(combo.ToDisplayString()));
            return;
        }

        // Several non-modifier keys held together: emit one step per main key with the same modifiers.
        foreach (var vk in mains)
        {
            var combo = new KeyCombo(modifiers, vk, KeyCatalog.NameFromVirtualKey(vk));
            Steps.Add(MacroStep.Key(combo.ToDisplayString()));
        }
    }
}

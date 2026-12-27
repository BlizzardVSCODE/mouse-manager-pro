using System.Drawing;
using System.Text.Json;
using MouseMaster.Core.AppMatching;
using MouseMaster.Core.Engine;
using MouseMaster.Core.Interop;
using MouseMaster.Core.Keys;
using MouseMaster.Core.Localization;
using MouseMaster.Core.Models;
using MouseMaster.Core.Storage;

namespace MouseMaster.App;

/// <summary>Owns config, engine, hook host, foreground watcher, hotkey and tray.</summary>
public sealed class AppController : IDisposable
{
    public const int HotkeyId = 0x4D4D;

    private readonly object _gate = new();
    private SynchronizationContext? _ui;
    private MouseMasterEngine _engine = null!;
    private HookHost? _host;
    private ForegroundWatcher? _watcher;
    private TrayService? _tray;
    private IntPtr _window;
    private bool _hotkeyRegistered;
    private Thread? _hotkeyThread;
    private uint _hotkeyThreadId;
    private bool _disposed;
    private Profile? _effectiveProfile;
    private ProfileSource _source;
    private string? _foreground;

    public AppConfig Config { get; private set; }
    public string ConfigPath { get; }
    public string DataDirectory { get; }
    public bool IsPaused { get; private set; }
    public string? HookError { get; private set; }
    public string? LoadWarning { get; private set; }
    public bool HookRunning => _host?.IsRunning == true;
    public bool RawInputRegistered => _host?.RawInputRegistered == true;
    public int RawDeviceCount => _host?.RawDeviceCount ?? 0;
    public int RawButtonEvents => _host?.RawButtonEventCount ?? 0;
    public string? ForegroundProcess { get { lock (_gate) return _foreground; } }
    public Profile? EffectiveProfile { get { lock (_gate) return _effectiveProfile; } }
    public ProfileSource Source { get { lock (_gate) return _source; } }

    public event Action? ConfigChanged;
    public event Action? StatusChanged;
    public event Action<ButtonEventInfo>? ButtonEvent;
    public event Action<ActivityInfo>? KeyActivity;
    public event Action? ShowRequested;
    public event Action? ExitRequested;

    public AppController(string? configPath = null)
    {
        ConfigPath = configPath ?? ConfigStore.DefaultConfigPath;
        DataDirectory = Path.GetDirectoryName(ConfigPath) ?? ConfigStore.DefaultDirectory;
        Config = AppConfig.CreateDefault();
    }

    public void Init(IntPtr windowHandle, Icon? trayIcon)
    {
        _window = windowHandle;
        _ui = SynchronizationContext.Current;
        Config = ConfigStore.Load(ConfigPath, out var loadWarning);
        LoadWarning = loadWarning;
        Config.Normalize();
        Config.StartWithWindows = StartupManager.IsEnabled();
        Config.ManualOverrideProfileId = null;
        L.SetLanguage(Config.Language);

        _engine = new MouseMasterEngine(new SendInputKeySender(), EffectiveForEngine, () => Config.RepeatWhileHeld);
        _engine.ButtonEvent += info => Post(() => ButtonEvent?.Invoke(info));
        _engine.KeyActivity += info => Post(() => KeyActivity?.Invoke(new ActivityInfo(info.Button, info.Keys, info.Phase)));

        _watcher = new ForegroundWatcher(250);
        _watcher.Changed += OnForegroundChanged;

        _tray = new TrayService(this, trayIcon ?? SystemIcons.Application);
        RefreshEffective(initial: true);
        _watcher.Start();
        EnableHook();
        RegisterHotkey();
    }

    public MouseMasterEngine Engine => _engine;

    private void Post(Action action)
    {
        var ctx = _ui;
        if (ctx == null) { action(); return; }
        ctx.Post(_ => action(), null);
    }

    private Profile? EffectiveForEngine()
    {
        lock (_gate)
        {
            if (IsPaused || !Config.Enabled) return null;
            return _effectiveProfile;
        }
    }

    // ------------------------------------------------------------------ effective profile

    private void RefreshEffective(bool initial = false)
    {
        var fg = ForegroundApp.GetProcessName();
        var changed = false;
        lock (_gate)
        {
            var overrideCleared = false;
            if (!initial && !string.Equals(AppMatcher.Normalize(_foreground), AppMatcher.Normalize(fg), StringComparison.Ordinal))
                overrideCleared = ProfileResolver.OnForegroundChanged(Config, _foreground, fg, OwnProcessName);

            _foreground = fg;
            _effectiveProfile = ProfileResolver.Resolve(Config, fg);
            _source = ProfileResolver.DescribeSource(Config, fg, out _);
            changed = overrideCleared;
        }
        if (changed)
        {
            try { ConfigStore.Save(ConfigPath, Config); } catch { /* keep running */ }
        }
    }

    private void OnForegroundChanged(string? oldProcess, string? newProcess)
    {
        var oldId = EffectiveProfile?.Id;
        var oldSource = Source;
        RefreshEffective();
        var newId = EffectiveProfile?.Id;
        if (oldId != newId || oldSource != Source)
        {
            Post(() =>
            {
                UpdateTrayText();
                StatusChanged?.Invoke();
            });
        }
    }

    private void RaiseConfigChanged() => Post(() => { ConfigChanged?.Invoke(); StatusChanged?.Invoke(); UpdateTrayText(); });
    private void RaiseStatusChanged() => Post(() => { StatusChanged?.Invoke(); UpdateTrayText(); });

    private void UpdateTrayText()
    {
        _tray?.UpdateText();
    }

    public void Save()
    {
        try { ConfigStore.Save(ConfigPath, Config); } catch { /* best effort */ }
    }

    // ------------------------------------------------------------------ master switch / pause

    public void SetPaused(bool paused)
    {
        if (!Config.Enabled) return;
        IsPaused = paused;
        if (paused) _engine.ReleaseAll();
        else if (!HookRunning) EnableHook();
        RefreshEffective();
        RaiseStatusChanged();
        Notify(L.T(paused ? "tray.notifyPaused" : "tray.notifyResumed"));
    }

    public void TogglePause()
    {
        if (!Config.Enabled)
        {
            SetEnabled(true);
            return;
        }
        SetPaused(!IsPaused);
    }

    public void SetEnabled(bool enabled)
    {
        if (Config.Enabled == enabled) return;
        Config.Enabled = enabled;
        if (!enabled) IsPaused = false;
        _engine.ReleaseAll();
        Save();
        if (enabled && !HookRunning) EnableHook();
        RefreshEffective();
        RaiseConfigChanged();
        Notify(L.T(enabled ? "tray.notifyEnabled" : "tray.notifyDisabled"));
    }

    public void HandleHotkey()
    {
        TogglePause();
    }

    public void RequestShow() => Post(() => ShowRequested?.Invoke());
    public void RequestExit() => Post(() => ExitRequested?.Invoke());

    public void Notify(string text)
    {
        if (!Config.ShowNotifications) return;
        _tray?.ShowBalloon(text);
    }

    // ------------------------------------------------------------------ hotkey

    // The hotkey lives on its own tiny thread with an hwnd-less message loop, so WM_HOTKEY is always delivered
    // to us no matter which UI framework owns the main window.
    public bool RegisterHotkey()
    {
        StopHotkeyThread();
        if (string.IsNullOrWhiteSpace(Config.MasterHotkey)) return true;
        if (!KeyCombo.TryParse(Config.MasterHotkey, out var combo, out _)) return true;

        uint mods = NativeMethods.MOD_NOREPEAT;
        if (combo.Modifiers.HasFlag(KeyModifiers.Ctrl)) mods |= NativeMethods.MOD_CONTROL;
        if (combo.Modifiers.HasFlag(KeyModifiers.Alt)) mods |= NativeMethods.MOD_ALT;
        if (combo.Modifiers.HasFlag(KeyModifiers.Shift)) mods |= NativeMethods.MOD_SHIFT;
        if (combo.Modifiers.HasFlag(KeyModifiers.Win)) mods |= NativeMethods.MOD_WIN;

        var vk = (uint)combo.VirtualKey;
        var ready = new ManualResetEventSlim(false);
        var ok = false;
        var thread = new Thread(() =>
        {
            _hotkeyThreadId = NativeMethods.GetCurrentThreadId();
            ok = NativeMethods.RegisterHotKey(IntPtr.Zero, HotkeyId, mods, vk);
            ready.Set();
            if (!ok) return;
            while (NativeMethods.GetMessage(out var msg, IntPtr.Zero, 0, 0) > 0)
            {
                if (msg.message == 0x0312 && (int)msg.wParam == HotkeyId) OnHotkeyPressed();
            }
            NativeMethods.UnregisterHotKey(IntPtr.Zero, HotkeyId);
        })
        {
            IsBackground = true,
            Name = "MouseMaster.Hotkey",
        };
        thread.Start();
        ready.Wait(2000);
        if (ok)
        {
            _hotkeyThread = thread;
            _hotkeyRegistered = true;
        }
        return ok;
    }

    private void StopHotkeyThread()
    {
        var thread = _hotkeyThread;
        _hotkeyThread = null;
        _hotkeyRegistered = false;
        if (thread == null) return;
        try
        {
            if (_hotkeyThreadId != 0) NativeMethods.PostThreadMessage(_hotkeyThreadId, NativeMethods.WM_QUIT, IntPtr.Zero, IntPtr.Zero);
            thread.Join(1500);
        }
        catch { /* already gone */ }
        _hotkeyThreadId = 0;
    }

    /// <summary>Sets and registers a new master hotkey. On failure the old hotkey is restored.</summary>
    public bool TrySetHotkey(string? newHotkey, out string? error)
    {
        error = null;
        var old = Config.MasterHotkey;
        Config.MasterHotkey = (newHotkey ?? "").Trim();
        if (RegisterHotkey())
        {
            Save();
            RaiseStatusChanged();
            return true;
        }
        Config.MasterHotkey = old;
        RegisterHotkey();
        error = L.F("settings.hotkeyFailed");
        return false;
    }

    public void OnHotkeyPressed()
    {
        if (!Config.Enabled)
        {
            SetEnabled(true);
            return;
        }
        TogglePause();
    }

    public void OnHotkeyRegistrationFailedOnStartup()
    {
        if (!string.IsNullOrWhiteSpace(Config.MasterHotkey) && !_hotkeyRegistered)
            Notify(L.F("tray.hotkeyConflict", Config.MasterHotkey));
    }

    // ------------------------------------------------------------------ hook

    public bool EnableHook()
    {
        if (_host != null && _host.IsRunning) return true;
        try
        {
            _host?.Dispose();
            _host = new HookHost(_engine);
            if (_host.Start())
            {
                HookError = null;
                return true;
            }
            HookError = _host.LastError ?? "Unknown error";
            _host.Dispose();
            _host = null;
        }
        catch (Exception ex)
        {
            HookError = ex.Message;
            _host = null;
        }
        return false;
    }

    public void RetryHook()
    {
        if (!EnableHook()) RaiseStatusChanged();
    }

    // ------------------------------------------------------------------ settings

    public void SetTheme(string theme)
    {
        Config.Theme = theme;
        Save();
        RaiseConfigChanged();
    }

    /// <summary>Screenshot hook: apply a theme or language for the shots without writing the config file.</summary>
    public void ApplyShotOverrides(string? theme, string? language)
    {
        var changed = false;
        if (theme is "dark" or "light") { Config.Theme = theme; changed = true; }
        if (language is "en" or "de") { Config.Language = language; L.SetLanguage(language); changed = true; }
        if (!changed) return;
        RaiseConfigChanged();
    }

    public void SetLanguage(string language)
    {
        Config.Language = language;
        L.SetLanguage(language);
        Save();
        RaiseConfigChanged();
    }

    public void SetAutoMode(bool auto)
    {
        Config.AutoMode = auto;
        if (!auto) Config.ManualOverrideProfileId = null;
        Save();
        RefreshEffective();
        RaiseConfigChanged();
    }

    public void SetRepeatWhileHeld(bool repeat)
    {
        Config.RepeatWhileHeld = repeat;
        Save();
        RaiseConfigChanged();
    }

    public void SetNotifications(bool show)
    {
        Config.ShowNotifications = show;
        Save();
        RaiseConfigChanged();
    }

    public void SetStartWithWindows(bool enabled)
    {
        var actual = StartupManager.Set(enabled);
        Config.StartWithWindows = actual;
        Save();
        RaiseConfigChanged();
    }

    private static readonly string OwnProcessName = System.Diagnostics.Process.GetCurrentProcess().ProcessName;

    public void ResetAll()
    {
        IsPaused = false;
        _engine.ReleaseAll();
        var startWithWindows = StartupManager.IsEnabled();
        var fresh = AppConfig.CreateDefault();
        fresh.StartWithWindows = startWithWindows;
        fresh.Theme = Config.Theme;
        fresh.Language = Config.Language;
        fresh.Normalize();
        Config = fresh;
        Save();
        RegisterHotkey();
        RefreshEffective();
        RaiseConfigChanged();
    }

    // ------------------------------------------------------------------ profiles

    private string UniqueProfileName(string desired)
    {
        var name = string.IsNullOrWhiteSpace(desired) ? "Profile" : desired.Trim();
        if (name.Length > 60) name = name[..60];
        if (Config.Profiles.All(p => !string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))) return name;
        for (var i = 2; i < 10000; i++)
        {
            var candidate = $"{name} ({i})";
            if (Config.Profiles.All(p => !string.Equals(p.Name, candidate, StringComparison.OrdinalIgnoreCase))) return candidate;
        }
        return name + " " + Profile.NewId();
    }

    public Profile AddProfile(string? name)
    {
        var profile = new Profile { Id = Profile.NewId(), Name = UniqueProfileName(name ?? "") };
        Config.Profiles.Add(profile);
        Save();
        RaiseConfigChanged();
        return profile;
    }

    public void RenameProfile(string profileId, string newName)
    {
        var profile = Config.FindProfile(profileId);
        if (profile == null || string.IsNullOrWhiteSpace(newName)) return;
        var trimmed = newName.Trim();
        if (trimmed.Length > 60) trimmed = trimmed[..60];
        // Avoid duplicate names (case-insensitive), except when keeping its own name.
        if (Config.Profiles.Any(p => p.Id != profileId && string.Equals(p.Name, trimmed, StringComparison.OrdinalIgnoreCase)))
            trimmed = UniqueProfileName(trimmed);
        profile.Name = trimmed;
        Save();
        RaiseConfigChanged();
    }

    public Profile? DuplicateProfile(string profileId)
    {
        var source = Config.FindProfile(profileId);
        if (source == null) return null;
        var copy = source.Clone(newIdentity: true);
        copy.Name = UniqueProfileName(source.Name + " " + L.T("profiles.copySuffix"));
        var index = Config.Profiles.IndexOf(source);
        Config.Profiles.Insert(index + 1, copy);
        Save();
        RaiseConfigChanged();
        return copy;
    }

    public bool DeleteProfile(string profileId)
    {
        if (Config.Profiles.Count <= 1) return false;
        var profile = Config.FindProfile(profileId);
        if (profile == null) return false;
        // Keep the default profile. Set another profile as default first.
        if (string.Equals(Config.ActiveProfileId, profileId, StringComparison.OrdinalIgnoreCase))
            return false;
        Config.Profiles.Remove(profile);
        if (string.Equals(Config.ManualOverrideProfileId, profileId, StringComparison.OrdinalIgnoreCase))
            Config.ManualOverrideProfileId = null;
        Save();
        RefreshEffective();
        RaiseConfigChanged();
        return true;
    }

    public void SetDefaultProfile(string profileId)
    {
        if (Config.FindProfile(profileId) == null) return;
        Config.ActiveProfileId = profileId;
        Config.ManualOverrideProfileId = null;
        Save();
        RefreshEffective();
        RaiseConfigChanged();
    }

    /// <summary>Manual pick from the tray or the profiles page. In auto mode this is an override.</summary>
    public void SelectProfileManually(string profileId)
    {
        if (Config.FindProfile(profileId) == null) return;
        if (!Config.Enabled) Config.Enabled = true;
        ProfileResolver.SelectManually(Config, profileId);
        IsPaused = false;
        Save();
        RefreshEffective();
        RaiseConfigChanged();
        Notify(L.F("tray.notifyProfile", Config.FindProfile(profileId)?.Name ?? ""));
    }

    public void ClearOverride()
    {
        Config.ManualOverrideProfileId = null;
        Save();
        RefreshEffective();
        RaiseConfigChanged();
    }

    public enum LinkResult { Linked, AlreadyExists, Invalid, Moved }

    public (LinkResult Result, string? MovedFrom) LinkApp(string profileId, string app)
    {
        var profile = Config.FindProfile(profileId);
        if (profile == null || !AppMatcher.IsUsable(app)) return (LinkResult.Invalid, null);
        var clean = AppMatcher.Clean(app);
        if (profile.Apps.Any(a => AppMatcher.Matches(a, clean))) return (LinkResult.AlreadyExists, null);

        string? movedFrom = null;
        foreach (var other in Config.Profiles.Where(p => p.Id != profileId))
        {
            var existing = other.Apps.FirstOrDefault(a => AppMatcher.Matches(a, clean));
            if (existing == null) continue;
            other.Apps.Remove(existing);
            movedFrom = other.Name;
        }
        profile.Apps.Add(clean);
        Save();
        RefreshEffective();
        RaiseConfigChanged();
        return (movedFrom == null ? LinkResult.Linked : LinkResult.Moved, movedFrom);
    }

    public void UnlinkApp(string profileId, string app)
    {
        var profile = Config.FindProfile(profileId);
        if (profile == null) return;
        profile.Apps.RemoveAll(a => AppMatcher.Matches(a, app));
        Save();
        RefreshEffective();
        RaiseConfigChanged();
    }

    /// <summary>Call after a mapping was changed in place. Saves and refreshes the engine.</summary>
    public void ProfileEdited()
    {
        Save();
        RefreshEffective();
        RaiseConfigChanged();
    }

    public ProfileImportResult ImportProfiles(string json)
    {
        var result = ProfileTransfer.Import(json, Config);
        if (result.Success)
        {
            Config.Normalize();
            Save();
            RefreshEffective();
            RaiseConfigChanged();
        }
        return result;
    }

    public void ExportProfiles(string path, string? profileId = null)
    {
        var json = profileId == null
            ? ProfileTransfer.Export(Config.Profiles)
            : ProfileTransfer.ExportOne(Config.FindProfile(profileId) ?? throw new InvalidOperationException("Profile not found."));
        File.WriteAllText(path, json);
    }

    public string ProfileExportJson(string? profileId = null)
        => profileId == null ? ProfileTransfer.Export(Config.Profiles) : ProfileTransfer.ExportOne(Config.FindProfile(profileId)!);

    public string DescribeSource(out string? foregroundApp)
    {
        foregroundApp = ForegroundProcess;
        var source = Source;
        var profile = EffectiveProfile;
        return source switch
        {
            ProfileSource.AutoApp => L.F("profiles.source.auto", AppMatcher.Clean(foregroundApp)),
            ProfileSource.ManualOverride => L.T("profiles.source.override"),
            ProfileSource.Disabled => L.T("profiles.source.disabled"),
            _ => L.T("profiles.source.manual"),
        };
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { _engine?.ReleaseAll(); } catch { }
        try { _watcher?.Dispose(); } catch { }
        try { _host?.Dispose(); } catch { }
        try
        {
            StopHotkeyThread();
        }
        catch { }
        try { _tray?.Dispose(); } catch { }
        try { _engine?.Dispose(); } catch { }
    }
}

/// <summary>UI friendly key activity record.</summary>
public sealed record ActivityInfo(int Button, string Keys, string Phase);

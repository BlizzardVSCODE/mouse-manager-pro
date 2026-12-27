using System.Diagnostics;
using MouseMaster.Core.Interop;
using MouseMaster.Core.Keys;

namespace MouseMaster.Core.Engine;

/// <summary>Runs the actions that are not plain key combos. Abstracted so the engine can be unit tested.</summary>
public interface IActionLauncher
{
    void TypeText(string text);
    void OpenProgram(string path, string arguments);
    void OpenFolder(string path);
    void OpenUrl(string url);
    void LockPc();
}

/// <summary>Real launcher: types text with SendInput, starts programs and addresses with the shell, locks the session.</summary>
public sealed class SystemActionLauncher : IActionLauncher
{
    private const int TypeKeyDelayMs = 8;

    public void TypeText(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        foreach (var c in text)
        {
            if (c == '\r') continue;
            if (c == '\n') { TapKey(0x0D); continue; }
            if (c == '\t') { TapKey(0x09); continue; }
            SendInputKeySender.SendUnicodeChar(c, up: false);
            SendInputKeySender.SendUnicodeChar(c, up: true);
            if (TypeKeyDelayMs > 0) Thread.Sleep(TypeKeyDelayMs);
        }
    }

    private static void TapKey(int vk)
    {
        SendInputKeySender.SendKey(vk, up: false);
        SendInputKeySender.SendKey(vk, up: true);
    }

    public void OpenProgram(string path, string arguments)
    {
        if (string.IsNullOrWhiteSpace(path)) return;
        var info = new ProcessStartInfo(path) { UseShellExecute = true };
        if (!string.IsNullOrWhiteSpace(arguments)) info.Arguments = arguments;
        Process.Start(info);
    }

    public void OpenFolder(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return;
        Process.Start(new ProcessStartInfo("explorer.exe", "\"" + path.Trim() + "\"") { UseShellExecute = true });
    }

    public void OpenUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return;
        Process.Start(new ProcessStartInfo(url.Trim()) { UseShellExecute = true });
    }

    public void LockPc()
    {
        NativeMethods.LockWorkStation();
    }
}

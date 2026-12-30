using System.Diagnostics;
using MouseMaster.Core.Interop;
using MouseMaster.Core.Keys;
using MouseMaster.Core.Models;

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
        // Second line of defence behind the validator: never hand quotes, line breaks or protocol addresses to the shell.
        var target = path.Trim();
        if (target.Contains('"') || target.Contains("://", StringComparison.Ordinal)) return;
        if (ActionValidator.HasControlChars(target) || ActionValidator.HasControlChars(arguments)) return;
        var info = new ProcessStartInfo(target) { UseShellExecute = true };
        if (!string.IsNullOrWhiteSpace(arguments)) info.Arguments = arguments.Trim();
        Process.Start(info);
    }

    public void OpenFolder(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return;
        var folder = path.Trim();
        // explorer.exe takes a raw command line, so a quote or line break could add extra arguments.
        if (folder.Contains('"') || ActionValidator.HasControlChars(folder)) return;
        Process.Start(new ProcessStartInfo("explorer.exe", "\"" + folder + "\"") { UseShellExecute = true });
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

using Microsoft.Win32;

namespace MouseMaster.App;

/// <summary>"Start with Windows" through the current user's Run key. No admin rights needed.</summary>
public static class StartupManager
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "Mouse Manager Pro";

    public static bool IsEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(ValueName) is string s && s.Length > 0;
        }
        catch
        {
            return false;
        }
    }

    public static bool Set(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (key == null) return IsEnabled();
            if (enabled)
            {
                var exe = Environment.ProcessPath ?? System.Windows.Forms.Application.ExecutablePath;
                key.SetValue(ValueName, $"\"{exe}\" --minimized");
            }
            else
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
            }
            return IsEnabled();
        }
        catch
        {
            return IsEnabled();
        }
    }
}

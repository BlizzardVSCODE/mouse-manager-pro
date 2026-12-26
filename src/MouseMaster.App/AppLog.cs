namespace MouseMaster.App;

/// <summary>Writes unexpected errors to a small log file. Never throws.</summary>
public static class AppLog
{
    private static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Mouse Manager Pro");

    public static string FilePath => Path.Combine(Folder, "error.log");

    public static void Write(string source, Exception? ex, string? note = null)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            var text = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {source}{(note != null ? " (" + note + ")" : "")}\r\n{ex}\r\n\r\n";
            File.AppendAllText(FilePath, text);
        }
        catch { /* logging must never crash the app */ }
    }
}

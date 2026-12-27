using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using MouseMaster.Core.Models;

namespace MouseMaster.Core.Storage;

/// <summary>Loads and saves config.json in %APPDATA%\Mouse Manager Pro.</summary>
public static class ConfigStore
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static string DefaultDirectory
        => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Mouse Manager Pro");

    public static string DefaultConfigPath => Path.Combine(DefaultDirectory, "config.json");

    public static string Serialize(AppConfig config) => JsonSerializer.Serialize(config, JsonOptions);

    public static AppConfig Deserialize(string json)
    {
        var config = JsonSerializer.Deserialize<AppConfig>(json, JsonOptions) ?? throw new InvalidDataException("The config file is empty.");
        config.Normalize();
        return config;
    }

    /// <summary>Loads the config. A missing or broken file gives a fresh default config instead of a crash.</summary>
    public static AppConfig Load(string path, out string? warning)
    {
        warning = null;
        try
        {
            if (!File.Exists(path))
            {
                var fresh = AppConfig.CreateDefault();
                fresh.Normalize();
                return fresh;
            }

            var json = File.ReadAllText(path);
            return Deserialize(json);
        }
        catch (Exception ex)
        {
            warning = "The settings file could not be read and was reset: " + ex.Message;
            try
            {
                if (File.Exists(path))
                {
                    var backup = path + ".broken-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".bak";
                    File.Copy(path, backup, overwrite: true);
                }
            }
            catch
            {
                // Backing up is best effort only.
            }
            var fallback = AppConfig.CreateDefault();
            fallback.Normalize();
            return fallback;
        }
    }

    private static readonly object SaveGate = new();

    /// <summary>Saves atomically: write a temp file, then replace the target.</summary>
    public static void Save(string path, AppConfig config)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        // The foreground watcher and the UI can save at the same time. Serialize writes.
        lock (SaveGate)
        {
            var temp = path + ".tmp";
            File.WriteAllText(temp, Serialize(config));
            File.Move(temp, path, overwrite: true);
        }
    }
}

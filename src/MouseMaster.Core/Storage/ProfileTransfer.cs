using System.Text.Json;
using MouseMaster.Core.Models;

namespace MouseMaster.Core.Storage;

public sealed class ProfileExportBundle
{
    public string Format { get; set; } = ProfileTransfer.FormatName;
    public int Version { get; set; } = 1;
    public string ExportedAt { get; set; } = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ");
    public string App { get; set; } = "MouseMaster";
    public List<Profile> Profiles { get; set; } = new();
}

public sealed class ProfileImportResult
{
    public List<Profile> Added { get; } = new();
    public List<string> Warnings { get; } = new();
    public bool Success => Added.Count > 0;
}

/// <summary>Exports profiles to JSON and imports them back. Tolerant to bundles, single profiles and full configs.</summary>
public static class ProfileTransfer
{
    public const string FormatName = "MouseMaster.Profiles";
    public const long MaxImportBytes = 5 * 1024 * 1024;

    public static string Export(IEnumerable<Profile> profiles)
    {
        var bundle = new ProfileExportBundle { Profiles = profiles.Select(p => p.Clone()).ToList() };
        return JsonSerializer.Serialize(bundle, ConfigStore.JsonOptions);
    }

    public static string ExportOne(Profile profile) => Export(new[] { profile });

    /// <summary>
    /// Imports profiles and adds them to <paramref name="config"/> with fresh ids and unique names.
    /// Accepts: an export bundle, a JSON array of profiles, a single profile, or a full config file.
    /// </summary>
    public static ProfileImportResult Import(string json, AppConfig config)
    {
        var result = new ProfileImportResult();
        if (string.IsNullOrWhiteSpace(json)) { result.Warnings.Add("The file is empty."); return result; }
        if (json.Length > MaxImportBytes) { result.Warnings.Add("The file is too large (maximum 5 MB)."); return result; }
        if (config == null) throw new ArgumentNullException(nameof(config));

        List<Profile> incoming;
        try
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
            incoming = ExtractProfiles(doc.RootElement, result.Warnings);
        }
        catch (JsonException ex)
        {
            result.Warnings.Add("This is not valid JSON: " + ex.Message);
            return result;
        }

        if (incoming.Count == 0)
        {
            if (result.Warnings.Count == 0) result.Warnings.Add("No profiles were found in the file.");
            return result;
        }

        config.Profiles ??= new List<Profile>();
        var existingIds = new HashSet<string>(config.Profiles.Select(p => p.Id), StringComparer.OrdinalIgnoreCase);
        var existingNames = new HashSet<string>(config.Profiles.Select(p => p.Name), StringComparer.OrdinalIgnoreCase);

        foreach (var raw in incoming)
        {
            if (raw == null) continue;
            Profile profile;
            try
            {
                profile = raw.Clone(newIdentity: true);
                if (string.IsNullOrWhiteSpace(profile.Name)) profile.Name = "Imported profile";
                profile.Name = UniqueName(profile.Name.Trim(), existingNames);
                profile.Id = UniqueId(existingIds);

                var badButtons = profile.Buttons.Where(kv => kv.Value == null || ActionValidator.Validate(kv.Value).Count > 0).Select(kv => kv.Key).ToList();
                foreach (var b in badButtons)
                {
                    profile.Buttons.Remove(b);
                    result.Warnings.Add($"\"{profile.Name}\": button {b} had an invalid action and was skipped.");
                }

                profile.Apps = (profile.Apps ?? new List<string>()).Where(a => !string.IsNullOrWhiteSpace(a)).Select(a => a.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                profile.Buttons ??= new Dictionary<int, ButtonAction>();
            }
            catch (Exception ex)
            {
                result.Warnings.Add("A profile could not be read: " + ex.Message);
                continue;
            }

            config.Profiles.Add(profile);
            result.Added.Add(profile);
        }

        return result;
    }

    private static List<Profile> ExtractProfiles(JsonElement root, List<string> warnings)
    {
        var list = new List<Profile>();
        switch (root.ValueKind)
        {
            case JsonValueKind.Array:
                foreach (var item in root.EnumerateArray())
                    AddProfileElement(item, list, warnings);
                break;

            case JsonValueKind.Object:
                if (root.TryGetProperty("profiles", out var profiles) && profiles.ValueKind == JsonValueKind.Array)
                {
                    // Export bundle or full config.
                    foreach (var item in profiles.EnumerateArray())
                        AddProfileElement(item, list, warnings);
                }
                else if (root.TryGetProperty("Profiles", out var profilesPascal) && profilesPascal.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in profilesPascal.EnumerateArray())
                        AddProfileElement(item, list, warnings);
                }
                else if (HasProfileShape(root))
                {
                    AddProfileElement(root, list, warnings);
                }
                else
                {
                    warnings.Add("This JSON file is not a MouseMaster profile export.");
                }
                break;

            default:
                warnings.Add("The file does not contain profiles.");
                break;
        }
        return list;
    }

    private static bool HasProfileShape(JsonElement element)
        => element.TryGetProperty("name", out _) || element.TryGetProperty("buttons", out _) || element.TryGetProperty("apps", out _);

    private static void AddProfileElement(JsonElement element, List<Profile> list, List<string> warnings)
    {
        if (element.ValueKind != JsonValueKind.Object) return;
        if (!HasProfileShape(element)) return;
        try
        {
            var profile = element.Deserialize<Profile>(ConfigStore.JsonOptions);
            if (profile != null) list.Add(profile);
        }
        catch (JsonException ex)
        {
            warnings.Add("A profile could not be read: " + ex.Message);
        }
    }

    private static string UniqueName(string name, HashSet<string> existing)
    {
        if (existing.Add(name)) return name;
        for (var i = 2; i < 10000; i++)
        {
            var candidate = $"{name} ({i})";
            if (existing.Add(candidate)) return candidate;
        }
        var fallback = name + " " + Guid.NewGuid().ToString("N")[..4];
        existing.Add(fallback);
        return fallback;
    }

    private static string UniqueId(HashSet<string> existing)
    {
        string id;
        do { id = Profile.NewId(); } while (!existing.Add(id));
        return id;
    }
}

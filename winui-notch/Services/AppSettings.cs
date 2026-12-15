using System.Text.Json;

namespace DynamicNotch.Services;

public sealed class AppSettings
{
    public bool StartWithWindows { get; set; } = true;
    public bool HoverPeek { get; set; } = true;
    public bool FollowCursorDisplay { get; set; } = true;

    public static string SettingsPath
    {
        get
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "WinNotch");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "settings.json");
        }
    }

    public static AppSettings Load()
    {
        try
        {
            var path = SettingsPath;
            if (!File.Exists(path)) return new AppSettings();
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize(json, AppJsonContext.Default.AppSettings) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public void Save()
    {
        try
        {
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(this, AppJsonContext.Default.AppSettings));
        }
        catch
        {
            // ignore disk failures
        }
    }
}

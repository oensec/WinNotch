using Microsoft.Win32;

namespace DynamicNotch.Services;

public static class StartupRegistration
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "WinNotch";
    private const string LegacyValueName = "DynamicNotch";

    public static bool IsEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: false);
            return key?.GetValue(ValueName) is string s && !string.IsNullOrWhiteSpace(s);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Resolve the best exe path for autostart (installed copy preferred).</summary>
    public static string? ResolveExePath()
    {
        var process = Environment.ProcessPath;
        if (!string.IsNullOrWhiteSpace(process) && File.Exists(process))
            return process;

        var installed = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Programs", "WinNotch", "WinNotch.exe");
        if (File.Exists(installed)) return installed;

        var legacy = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Programs", "DynamicNotch", "DynamicNotch.exe");
        if (File.Exists(legacy)) return legacy;

        return null;
    }

    public static void SetEnabled(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true)
                ?? Registry.CurrentUser.CreateSubKey(RunKey);
            if (key is null) return;

            // Drop the old Run value if it still exists.
            key.DeleteValue(LegacyValueName, throwOnMissingValue: false);

            if (!enabled)
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
                return;
            }

            var exe = ResolveExePath();
            if (string.IsNullOrWhiteSpace(exe)) return;
            key.SetValue(ValueName, $"\"{exe}\"");
        }
        catch
        {
            // ignore registry failures
        }
    }

    /// <summary>
    /// First install / every launch: keep Run key pointing at the current exe
    /// so reboot always starts WinNotch when autostart is on.
    /// </summary>
    public static void EnsureRegistered(bool enabled)
    {
        if (!enabled)
        {
            SetEnabled(false);
            return;
        }

        SetEnabled(true);
    }
}

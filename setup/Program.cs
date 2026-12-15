using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;

internal static class Program
{
    private const string AppName = "WinNotch";

    [STAThread]
    private static void Main()
    {
        try
        {
            var dest = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs", AppName);

            Directory.CreateDirectory(dest);
            ExtractPayload(dest);

            var exe = Path.Combine(dest, "WinNotch.exe");
            if (!File.Exists(exe))
                throw new FileNotFoundException("WinNotch.exe missing after install.", exe);

            try { CreateStartMenuLauncher(exe, dest); } catch { /* optional */ }
            try { EnableAutostart(exe); } catch { /* optional */ }
            Launch(exe, dest);
        }
        catch (Exception ex)
        {
            try
            {
                MessageBox(IntPtr.Zero,
                    "WinNotch setup failed:\n" + ex.Message,
                    "WinNotch Setup",
                    0x00000010);
            }
            catch { /* ignore */ }
            Environment.Exit(1);
        }
    }

    private static void ExtractPayload(string dest)
    {
        var asm = Assembly.GetExecutingAssembly();
        using var stream = asm.GetManifestResourceStream("WinNotch.zip")
            ?? throw new InvalidOperationException("Installer payload missing.");

        var tempZip = Path.Combine(Path.GetTempPath(), "WinNotch-install-" + Guid.NewGuid().ToString("N") + ".zip");
        try
        {
            using (var fs = File.Create(tempZip))
                stream.CopyTo(fs);

            foreach (var entry in Directory.EnumerateFileSystemEntries(dest))
            {
                try
                {
                    if (Directory.Exists(entry)) Directory.Delete(entry, true);
                    else File.Delete(entry);
                }
                catch { /* in-use files skipped */ }
            }

            ZipFile.ExtractToDirectory(tempZip, dest, overwriteFiles: true);
        }
        finally
        {
            try { File.Delete(tempZip); } catch { /* ignore */ }
        }
    }

    /// <summary>Start Menu entry without COM (avoids BuiltInComInterop trim/feature-switch failures).</summary>
    private static void CreateStartMenuLauncher(string exe, string workDir)
    {
        var programs = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
            "Programs");
        Directory.CreateDirectory(programs);

        var cmdPath = Path.Combine(programs, AppName + ".cmd");
        var content =
            "@echo off" + Environment.NewLine +
            "start \"\" /D \"" + workDir + "\" \"" + exe + "\"" + Environment.NewLine;
        File.WriteAllText(cmdPath, content);
    }

    private static void EnableAutostart(string exe)
    {
        using var key = Registry.CurrentUser.OpenSubKey(
            @"Software\Microsoft\Windows\CurrentVersion\Run", writable: true)
            ?? Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
        key?.SetValue(AppName, "\"" + exe + "\"");
    }

    private static void Launch(string exe, string workDir)
    {
        Process.Start(new ProcessStartInfo(exe)
        {
            WorkingDirectory = workDir,
            UseShellExecute = true
        });
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int MessageBox(IntPtr hWnd, string text, string caption, uint type);
}

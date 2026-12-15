using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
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

            try { CreateStartMenuShortcut(exe, dest); } catch { /* optional */ }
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

    private static void CreateStartMenuShortcut(string exe, string workDir)
    {
        var programs = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
            "Programs");
        Directory.CreateDirectory(programs);
        var lnk = Path.Combine(programs, AppName + ".lnk");

        var shellType = Type.GetTypeFromProgID("WScript.Shell")
            ?? throw new InvalidOperationException("WScript.Shell unavailable.");
        var shell = Activator.CreateInstance(shellType)
            ?? throw new InvalidOperationException("Could not create WScript.Shell.");
        var shortcut = shellType.InvokeMember(
            "CreateShortcut",
            BindingFlags.InvokeMethod,
            null,
            shell,
            new object[] { lnk })
            ?? throw new InvalidOperationException("Could not create shortcut.");

        var shortcutType = shortcut.GetType();
        shortcutType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { exe });
        shortcutType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workDir });
        shortcutType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { AppName });
        var ico = Path.Combine(workDir, "Assets", "AppIcon.ico");
        if (File.Exists(ico))
            shortcutType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { ico });
        shortcutType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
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

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern int MessageBox(IntPtr hWnd, string text, string caption, uint type);
}

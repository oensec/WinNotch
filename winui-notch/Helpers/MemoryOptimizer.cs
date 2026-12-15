using System.Diagnostics;
using System.Runtime.InteropServices;

namespace DynamicNotch.Helpers;

/// <summary>Light-touch working-set trim for idle tray / collapsed mode.</summary>
public static class MemoryOptimizer
{
    public static void TrimWorkingSet()
    {
        try
        {
            GC.Collect(2, GCCollectionMode.Optimized, blocking: false, compacting: true);
            GC.WaitForPendingFinalizers();
            var handle = Process.GetCurrentProcess().Handle;
            _ = SetProcessWorkingSetSize(handle, new IntPtr(-1), new IntPtr(-1));
        }
        catch
        {
            // ignore — best-effort
        }
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetProcessWorkingSetSize(IntPtr hProcess, IntPtr dwMinimumWorkingSetSize, IntPtr dwMaximumWorkingSetSize);
}

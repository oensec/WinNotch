using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;
using WinRT.Interop;

namespace DynamicNotch.Helpers;

public static class WindowOverlay
{
    private const int GwlStyle = -16;
    private const int GwlExStyle = -20;
    private const int WsCaption = 0x00C00000;
    private const int WsThickFrame = 0x00040000;
    private const int WsBorder = 0x00800000;
    private const int WsPopup = unchecked((int)0x80000000);
    private const int WsVisible = 0x10000000;
    private const int WsExToolWindow = 0x00000080;
    private const int WsExAppWindow = 0x00040000;
    private const int WsExNoActivate = 0x08000000;
    private const int WsExWindowEdge = 0x00000100;
    private const int WsExClientEdge = 0x00000200;
    private const int DwmwaBorderColor = 34;
    private const int DwmwaCaptionColor = 35;
    private const int DwmwaColorNone = unchecked((int)0xFFFFFFFE);
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwcpDonotround = 1;

    public static void ConfigureAsNotch(Window window)
    {
        var hwnd = WindowNative.GetWindowHandle(window);
        var appWindow = window.AppWindow;

        if (appWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsResizable = false;
            presenter.IsMinimizable = false;
            presenter.IsMaximizable = false;
            presenter.SetBorderAndTitleBar(false, false);
            presenter.IsAlwaysOnTop = true;
        }

        appWindow.IsShownInSwitchers = false;
        appWindow.TitleBar.ExtendsContentIntoTitleBar = true;

        var style = GetWindowLong(hwnd, GwlStyle);
        style &= ~(WsCaption | WsThickFrame | WsBorder);
        style |= WsPopup | WsVisible;
        _ = SetWindowLong(hwnd, GwlStyle, style);

        var ex = GetWindowLong(hwnd, GwlExStyle);
        ex |= WsExToolWindow | WsExNoActivate;
        ex &= ~(WsExAppWindow | WsExWindowEdge | WsExClientEdge);
        _ = SetWindowLong(hwnd, GwlExStyle, ex);

        _ = SetWindowRgn(hwnd, IntPtr.Zero, true);
        KillSystemChrome(hwnd);
    }

    public static void KillSystemChrome(IntPtr hwnd)
    {
        // Transparent DWM border — black path seals the top; avoids a white hairline.
        var none = DwmwaColorNone;
        _ = DwmSetWindowAttribute(hwnd, DwmwaBorderColor, ref none, sizeof(int));
        _ = DwmSetWindowAttribute(hwnd, DwmwaCaptionColor, ref none, sizeof(int));
        var noRound = DwmwcpDonotround;
        _ = DwmSetWindowAttribute(hwnd, DwmwaWindowCornerPreference, ref noRound, sizeof(int));
    }

    /// <summary>
    /// Places the notch. <paramref name="widthDip"/>/<paramref name="heightDip"/> are XAML DIPs;
    /// converted to physical pixels via the window DPI so 125%/150%/200% scaling stays correct.
    /// Overscans <see cref="MacNotchGeometry.TopSeal"/> physical px above the display top.
    /// </summary>
    public static void MoveSize(Window window, int centerXPhysical, int topPhysical, double widthDip, double heightDip)
    {
        var scale = GetDpiScale(window);
        var width = Math.Max(1, (int)Math.Round(widthDip * scale));
        var height = Math.Max(1, (int)Math.Round(heightDip * scale));
        var seal = Math.Max(1, (int)Math.Round(MacNotchGeometry.TopSeal * scale));
        var x = centerXPhysical - width / 2;
        window.AppWindow.MoveAndResize(new RectInt32(
            x,
            topPhysical - seal,
            width,
            height + seal));
    }

    public static double GetDpiScale(Window window)
    {
        try
        {
            if (window.Content?.XamlRoot is { } root && root.RasterizationScale > 0)
                return root.RasterizationScale;
        }
        catch { /* fall through */ }

        try
        {
            var hwnd = WindowNative.GetWindowHandle(window);
            var dpi = GetDpiForWindow(hwnd);
            if (dpi > 0) return dpi / 96.0;
        }
        catch { /* fall through */ }

        return 1.0;
    }

    /// <summary>Left edge so a window of <paramref name="width"/> is dead-centered on the display.</summary>
    public static PointInt32 DisplayCenterTop(Window window, int width, bool followCursor = true)
    {
        var bounds = DisplayBounds(window, followCursor);
        var x = bounds.X + (bounds.Width - width) / 2;
        return new PointInt32(x, bounds.Y);
    }

    /// <summary>Horizontal midpoint of the target display (physical px).</summary>
    public static int DisplayCenterX(Window window, bool followCursor = true)
    {
        var bounds = DisplayBounds(window, followCursor);
        return bounds.X + bounds.Width / 2;
    }

    public static int DisplayTop(Window window, bool followCursor = true) =>
        DisplayBounds(window, followCursor).Y;

    /// <summary>
    /// Prefer the monitor under the cursor (multi-monitor), else the window's display, else primary.
    /// </summary>
    public static RectInt32 DisplayBounds(Window window, bool followCursor = true)
    {
        if (followCursor && GetCursorPos(out var pt))
        {
            try
            {
                var display = DisplayArea.GetFromPoint(new PointInt32(pt.X, pt.Y), DisplayAreaFallback.Primary);
                return display.OuterBounds;
            }
            catch { /* fall through */ }
        }

        try
        {
            var hwnd = WindowNative.GetWindowHandle(window);
            var windowId = Win32Interop.GetWindowIdFromWindow(hwnd);
            var display = DisplayArea.GetFromWindowId(windowId, DisplayAreaFallback.Primary);
            return display.OuterBounds;
        }
        catch
        {
            var primary = DisplayArea.Primary;
            return primary.OuterBounds;
        }
    }

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT lpPoint);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    public static string PositionPath()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WinNotch");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, "position.txt");
    }

    public static PointInt32? LoadSavedPosition()
    {
        try
        {
            var path = PositionPath();
            if (!File.Exists(path)) return null;
            var parts = File.ReadAllText(path).Split(',');
            if (parts.Length != 2) return null;
            return new PointInt32(int.Parse(parts[0]), int.Parse(parts[1]));
        }
        catch { return null; }
    }

    public static void SavePosition(int x, int y)
    {
        try { File.WriteAllText(PositionPath(), $"{x},{y}"); }
        catch { /* ignore */ }
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, bool bRedraw);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
}

using System.Runtime.InteropServices;

namespace DynamicNotch.Services;

/// <summary>Native Shell_NotifyIcon tray — no WinForms conflict with WinUI.</summary>
public sealed class TrayService : IDisposable
{
    private const int WmApp = 0x8000;
    private const int WmTray = WmApp + 1;
    private const int WmLButtonDblClk = 0x0203;
    private const int WmRButtonUp = 0x0205;
    private const int NimAdd = 0x00000000;
    private const int NimModify = 0x00000001;
    private const int NimDelete = 0x00000002;
    private const int NifMessage = 0x00000001;
    private const int NifIcon = 0x00000002;
    private const int NifTip = 0x00000004;
    private const int MfString = 0x00000000;
    private const int MfSeparator = 0x00000800;
    private const int MfChecked = 0x00000008;
    private const int TpmLeftAlign = 0x0000;
    private const int TpmRightButton = 0x0002;
    private const int TpmReturnCmd = 0x0100;
    private const uint IdShow = 1001;
    private const uint IdHide = 1002;
    private const uint IdStartup = 1003;
    private const uint IdExit = 1004;

    private readonly IntPtr _hwnd;
    private readonly WndProc _wndProc;
    private readonly bool _startWithWindows;
    private IntPtr _iconHandle;
    private bool _added;
    private bool _disposed;
    private bool _startupChecked;

    public event Action? ShowRequested;
    public event Action? HideRequested;
    public event Action? ExitRequested;
    public event Action<bool>? StartWithWindowsChanged;

    public TrayService(Func<bool> getStartWithWindows)
    {
        _startWithWindows = getStartWithWindows();
        _startupChecked = _startWithWindows;
        _wndProc = WindowProc;
        _hwnd = CreateMessageWindow();
        _iconHandle = LoadIconHandle();
        AddIcon();
    }

    public void SetStartWithWindowsChecked(bool enabled) => _startupChecked = enabled;

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_added)
        {
            var data = BuildData();
            Shell_NotifyIcon(NimDelete, ref data);
            _added = false;
        }
        if (_iconHandle != IntPtr.Zero)
        {
            DestroyIcon(_iconHandle);
            _iconHandle = IntPtr.Zero;
        }
        if (_hwnd != IntPtr.Zero)
            DestroyWindow(_hwnd);
    }

    private void AddIcon()
    {
        var data = BuildData();
        _added = Shell_NotifyIcon(NimAdd, ref data);
    }

    private NOTIFYICONDATA BuildData()
    {
        return new NOTIFYICONDATA
        {
            cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATA>(),
            hWnd = _hwnd,
            uID = 1,
            uFlags = NifMessage | NifIcon | NifTip,
            uCallbackMessage = WmTray,
            hIcon = _iconHandle,
            szTip = "WinNotch"
        };
    }

    private IntPtr CreateMessageWindow()
    {
        var className = "DynamicNotchTrayWnd_" + Guid.NewGuid().ToString("N");
        var wc = new WNDCLASS
        {
            lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_wndProc),
            hInstance = GetModuleHandle(null),
            lpszClassName = className
        };
        RegisterClass(ref wc);
        return CreateWindowEx(0, className, "DynamicNotchTray", 0, 0, 0, 0, 0, HWND_MESSAGE, IntPtr.Zero, wc.hInstance, IntPtr.Zero);
    }

    private IntPtr WindowProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        if (msg == WmTray)
        {
            var mouse = lParam.ToInt32() & 0xFFFF;
            if (mouse == WmLButtonDblClk)
                ShowRequested?.Invoke();
            else if (mouse == WmRButtonUp)
                ShowContextMenu();
            return IntPtr.Zero;
        }

        if (msg == 0x0011 /* WM_QUERYENDSESSION */ || msg == 0x0016 /* WM_ENDSESSION */)
            return new IntPtr(1);

        return DefWindowProc(hWnd, msg, wParam, lParam);
    }

    private void ShowContextMenu()
    {
        GetCursorPos(out var pt);
        var menu = CreatePopupMenu();
        AppendMenu(menu, MfString, IdShow, "Show WinNotch");
        AppendMenu(menu, MfString, IdHide, "Hide");
        AppendMenu(menu, MfSeparator, 0, string.Empty);
        AppendMenu(menu, (uint)(MfString | (_startupChecked ? MfChecked : 0)), IdStartup, "Start with Windows");
        AppendMenu(menu, MfSeparator, 0, string.Empty);
        AppendMenu(menu, MfString, IdExit, "Exit");

        SetForegroundWindow(_hwnd);
        var cmd = (uint)TrackPopupMenu(menu, TpmLeftAlign | TpmRightButton | TpmReturnCmd, pt.X, pt.Y, 0, _hwnd, IntPtr.Zero);
        DestroyMenu(menu);

        switch (cmd)
        {
            case IdShow: ShowRequested?.Invoke(); break;
            case IdHide: HideRequested?.Invoke(); break;
            case IdStartup:
                _startupChecked = !_startupChecked;
                StartWithWindowsChanged?.Invoke(_startupChecked);
                break;
            case IdExit: ExitRequested?.Invoke(); break;
        }
    }

    private static IntPtr LoadIconHandle()
    {
        try
        {
            var baseDir = AppContext.BaseDirectory;
            var ico = Path.Combine(baseDir, "Assets", "AppIcon.ico");
            if (File.Exists(ico))
            {
                var h = LoadImage(IntPtr.Zero, ico, IMAGE_ICON, 0, 0, LR_LOADFROMFILE | LR_DEFAULTSIZE);
                if (h != IntPtr.Zero) return h;
            }

            var exe = Environment.ProcessPath;
            if (!string.IsNullOrWhiteSpace(exe) && File.Exists(exe))
            {
                var h = ExtractIcon(GetModuleHandle(null), exe, 0);
                if (h != IntPtr.Zero) return h;
            }
        }
        catch { /* fall through */ }

        return LoadIcon(IntPtr.Zero, IDI_APPLICATION);
    }

    private static readonly IntPtr HWND_MESSAGE = new(-3);
    private const int IMAGE_ICON = 1;
    private const uint LR_LOADFROMFILE = 0x0010;
    private const uint LR_DEFAULTSIZE = 0x0040;
    private static readonly IntPtr IDI_APPLICATION = new(32512);

    private delegate IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NOTIFYICONDATA
    {
        public uint cbSize;
        public IntPtr hWnd;
        public uint uID;
        public uint uFlags;
        public uint uCallbackMessage;
        public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szTip;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WNDCLASS
    {
        public uint style;
        public IntPtr lpfnWndProc;
        public int cbClsExtra;
        public int cbWndExtra;
        public IntPtr hInstance;
        public IntPtr hIcon;
        public IntPtr hCursor;
        public IntPtr hbrBackground;
        public string? lpszMenuName;
        public string lpszClassName;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern bool Shell_NotifyIcon(int dwMessage, ref NOTIFYICONDATA lpData);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern ushort RegisterClass(ref WNDCLASS lpWndClass);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateWindowEx(int dwExStyle, string lpClassName, string lpWindowName, int dwStyle, int x, int y, int nWidth, int nHeight, IntPtr hWndParent, IntPtr hMenu, IntPtr hInstance, IntPtr lpParam);

    [DllImport("user32.dll")]
    private static extern bool DestroyWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern IntPtr DefWindowProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT lpPoint);

    [DllImport("user32.dll")]
    private static extern IntPtr CreatePopupMenu();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool AppendMenu(IntPtr hMenu, uint uFlags, uint uIDNewItem, string lpNewItem);

    [DllImport("user32.dll")]
    private static extern bool DestroyMenu(IntPtr hMenu);

    [DllImport("user32.dll")]
    private static extern int TrackPopupMenu(IntPtr hMenu, uint uFlags, int x, int y, int nReserved, IntPtr hWnd, IntPtr prcRect);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr LoadImage(IntPtr hInst, string name, int type, int cx, int cy, uint fuLoad);

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr hIcon);

    [DllImport("user32.dll")]
    private static extern IntPtr LoadIcon(IntPtr hInstance, IntPtr lpIconName);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr ExtractIcon(IntPtr hInst, string lpszExeFileName, int nIconIndex);
}

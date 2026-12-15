using System.Diagnostics;
using DynamicNotch.Controls;
using DynamicNotch.Helpers;
using DynamicNotch.Services;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.System;

namespace DynamicNotch;

public sealed partial class MainWindow : Window
{
    private readonly DispatcherTimer _leaveTimer = new() { Interval = TimeSpan.FromMilliseconds(700) };
    private readonly DispatcherTimer _displayTimer = new() { Interval = TimeSpan.FromSeconds(8) };
    private readonly DispatcherTimer _trimTimer = new() { Interval = TimeSpan.FromMinutes(3) };
    private readonly TrayService _tray;
    private readonly AppSettings _settings;

    private double _curW = Controls.DynamicNotch.CollapsedWidth;
    private double _curH = Controls.DynamicNotch.CollapsedHeight;
    private double _targetW = Controls.DynamicNotch.CollapsedWidth;
    private double _targetH = Controls.DynamicNotch.CollapsedHeight;
    private double _velW;
    private double _velH;
    private bool _pointerInNotch;
    private bool _animating;
    private bool _ignoreLeave;
    private bool _peeking;
    private bool _hiddenToTray;
    private long _lastToggleMs;
    private int _centerX;
    private int _displayY;
    private int _lastWinW = -1;
    private int _lastWinH = -1;
    private int _lastWinX = int.MinValue;
    private long _lastTickMs = Environment.TickCount64;

    public MainWindow()
    {
        InitializeComponent();
        ExtendsContentIntoTitleBar = true;
        _settings = App.Settings.Current;

        _tray = new TrayService(() => _settings.StartWithWindows);
        _tray.ShowRequested += () => DispatcherQueue.TryEnqueue(ShowFromTray);
        _tray.HideRequested += () => DispatcherQueue.TryEnqueue(HideToTray);
        _tray.ExitRequested += () => DispatcherQueue.TryEnqueue(ExitApp);
        _tray.StartWithWindowsChanged += enabled => DispatcherQueue.TryEnqueue(() =>
        {
            _settings.StartWithWindows = enabled;
            StartupRegistration.SetEnabled(enabled);
            App.Settings.Save();
            _tray.SetStartWithWindowsChecked(enabled);
        });

        Notch.CollapsedWidthHint += width =>
        {
            if (Notch.IsExpanded || _peeking) return;
            _targetW = width;
            StartAnim();
        };

        Notch.PointerEntered += (_, _) =>
        {
            _pointerInNotch = true;
            _leaveTimer.Stop();
            TryHoverPeek(enter: true);
        };
        Notch.PointerExited += (_, _) =>
        {
            _pointerInNotch = false;
            if (_ignoreLeave || _animating) return;
            if (Notch.IsExpanded)
            {
                _leaveTimer.Stop();
                _leaveTimer.Start();
                return;
            }
            TryHoverPeek(enter: false);
        };

        _leaveTimer.Tick += (_, _) =>
        {
            _leaveTimer.Stop();
            if (!_pointerInNotch && !_animating && Notch.IsExpanded)
                CollapseNotch();
        };

        _displayTimer.Tick += (_, _) =>
        {
            if (_hiddenToTray || Notch.IsExpanded || _animating) return;
            RecenterToDisplay(forceMove: false);
        };
        _displayTimer.Start();

        _trimTimer.Tick += (_, _) =>
        {
            if (_animating || Notch.IsExpanded) return;
            // Re-assert autostart path (exe move / publish update) + trim RAM.
            if (_settings.StartWithWindows)
                StartupRegistration.EnsureRegistered(true);
            MemoryOptimizer.TrimWorkingSet();
        };
        _trimTimer.Start();

        Activated += (_, _) =>
        {
            if (AppWindow.Presenter is OverlappedPresenter p)
                p.IsAlwaysOnTop = true;
            if (!_hiddenToTray)
                RecenterToDisplay(forceMove: false);
        };

        Closed += (_, _) =>
        {
            StopAnim();
            _leaveTimer.Stop();
            _displayTimer.Stop();
            _trimTimer.Stop();
            _tray.Dispose();
        };

        Bootstrap();
    }

    private void Bootstrap()
    {
        WindowOverlay.ConfigureAsNotch(this);
        Notch.SetSize(_curW, _curH, false);
        RecenterToDisplay(forceMove: false);
        var w = (int)_curW;
        var h = (int)_curH;
        var x = _centerX - w / 2;
        _lastWinW = w;
        _lastWinH = h;
        _lastWinX = x;
        WindowOverlay.MoveSize(this, x, _displayY, w, h);
    }

    private void RecenterToDisplay(bool forceMove)
    {
        var follow = _settings.FollowCursorDisplay;
        var cx = WindowOverlay.DisplayCenterX(this, follow);
        var top = WindowOverlay.DisplayTop(this, follow);
        if (!forceMove && cx == _centerX && top == _displayY) return;

        _centerX = cx;
        _displayY = top;
        var w = (int)Math.Round(_curW);
        var h = (int)Math.Round(_curH);
        var x = _centerX - w / 2;
        if (w != _lastWinW || h != _lastWinH || x != _lastWinX || forceMove)
        {
            _lastWinW = w;
            _lastWinH = h;
            _lastWinX = x;
            if (!_hiddenToTray)
                WindowOverlay.MoveSize(this, x, _displayY, w, h);
        }
    }

    private void TryHoverPeek(bool enter)
    {
        if (!_settings.HoverPeek || Notch.IsExpanded || _animating || _hiddenToTray) return;

        if (enter)
        {
            _peeking = true;
            _targetW = Controls.DynamicNotch.PeekWidth;
            _targetH = Controls.DynamicNotch.PeekHeight;
            StartAnim();
        }
        else if (_peeking)
        {
            _peeking = false;
            _targetW = Controls.DynamicNotch.CollapsedWidth;
            _targetH = Controls.DynamicNotch.CollapsedHeight;
            StartAnim();
        }
    }

    private MenuFlyout BuildMenu()
    {
        var menu = new MenuFlyout();

        void Add(string label, Action action)
        {
            var item = new MenuFlyoutItem { Text = label };
            item.Click += (_, _) => action();
            menu.Items.Add(item);
        }

        Add("File Explorer", () => Launch("explorer.exe"));
        Add("Settings", () => Launch("ms-settings:"));
        Add("Control Panel", () => Launch("control.exe"));
        Add("Task Manager", () => Launch("taskmgr.exe"));
        menu.Items.Add(new MenuFlyoutSeparator());

        Add(Notch.QuietHours.ManualEnabled ? "Quiet hours: Off" : "Quiet hours: On",
            () => Notch.QuietHours.ToggleManual());

        Add(_settings.StartWithWindows ? "Start with Windows: On" : "Start with Windows: Off", () =>
        {
            _settings.StartWithWindows = !_settings.StartWithWindows;
            StartupRegistration.SetEnabled(_settings.StartWithWindows);
            App.Settings.Save();
            _tray.SetStartWithWindowsChecked(_settings.StartWithWindows);
        });

        Add(_settings.HoverPeek ? "Hover peek: On" : "Hover peek: Off", () =>
        {
            _settings.HoverPeek = !_settings.HoverPeek;
            App.Settings.Save();
            if (!_settings.HoverPeek && _peeking)
                TryHoverPeek(enter: false);
        });

        menu.Items.Add(new MenuFlyoutSeparator());
        Add("Hide to tray", HideToTray);
        Add("Collapse", CollapseNotch);
        var exit = new MenuFlyoutItem { Text = "Exit WinNotch" };
        exit.Click += (_, _) => ExitApp();
        menu.Items.Add(exit);
        return menu;
    }

    private void Notch_Tapped(object sender, TappedRoutedEventArgs e)
    {
        e.Handled = true;
        if (_animating) return;

        if (!Notch.IsExpanded)
        {
            if (!TryToggleGate()) return;
            ExpandNotch();
            return;
        }

        if (IsFromInteractive(e.OriginalSource as DependencyObject)) return;
        if (!TryToggleGate()) return;
        CollapseNotch();
    }

    private bool TryToggleGate()
    {
        var now = Environment.TickCount64;
        if (now - _lastToggleMs < 280) return false;
        _lastToggleMs = now;
        return true;
    }

    private void Notch_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (Notch.IsExpanded || _animating) return;
        if (e.GetCurrentPoint(Notch).Properties.IsRightButtonPressed) return;
        e.Handled = true;
        if (!TryToggleGate()) return;
        ExpandNotch();
    }

    private void Notch_RightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        e.Handled = true;
        if (IsFromInteractive(e.OriginalSource as DependencyObject)) return;
        BuildMenu().ShowAt(Notch, new FlyoutShowOptions
        {
            Position = e.GetPosition(Notch),
            ShowMode = FlyoutShowMode.Standard
        });
    }

    private static bool IsFromInteractive(DependencyObject? src)
    {
        while (src is not null)
        {
            if (src is ButtonBase or Slider or ScrollBar or MenuFlyoutItem)
                return true;
            src = VisualTreeHelper.GetParent(src);
        }
        return false;
    }

    private void ExpandNotch()
    {
        _leaveTimer.Stop();
        _ignoreLeave = true;
        _peeking = false;
        RecenterToDisplay(forceMove: false);
        _targetW = Controls.DynamicNotch.ExpandedWidth;
        _targetH = Controls.DynamicNotch.ExpandedHeight;
        Notch.SetSize(_curW, _curH, expanded: true);
        StartAnim();
    }

    private void CollapseNotch()
    {
        _leaveTimer.Stop();
        _ignoreLeave = true;
        _peeking = false;
        _targetW = Controls.DynamicNotch.CollapsedWidth;
        _targetH = Controls.DynamicNotch.CollapsedHeight;
        Notch.SetSize(_curW, _curH, expanded: false);
        StartAnim();
    }

    private void ShowFromTray()
    {
        _hiddenToTray = false;
        RecenterToDisplay(forceMove: true);
        AppWindow.Show();
        Activate();
    }

    private void HideToTray()
    {
        if (Notch.IsExpanded) CollapseNotch();
        _hiddenToTray = true;
        _peeking = false;
        AppWindow.Hide();
        MemoryOptimizer.TrimWorkingSet();
    }

    private void StartAnim()
    {
        if (_animating) return;
        _animating = true;
        _lastTickMs = Environment.TickCount64;
        CompositionTarget.Rendering += OnRendering;
    }

    private void StopAnim()
    {
        if (!_animating) return;
        _animating = false;
        CompositionTarget.Rendering -= OnRendering;
        _ = DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
        {
            _ignoreLeave = false;
            if (!_pointerInNotch && Notch.IsExpanded)
            {
                _leaveTimer.Stop();
                _leaveTimer.Start();
            }
        });
    }

    private void OnRendering(object? sender, object e)
    {
        var now = Environment.TickCount64;
        var dt = Math.Clamp((now - _lastTickMs) / 1000.0, 0.001, 0.033);
        _lastTickMs = now;

        // Slightly softer spring for production feel.
        const double stiffness = 300;
        const double damping = 26;
        Spring(ref _curW, ref _velW, _targetW, stiffness, damping, dt);
        Spring(ref _curH, ref _velH, _targetH, stiffness, damping, dt);
        Notch.SetSize(_curW, _curH, Notch.IsExpanded);

        var w = (int)Math.Round(_curW);
        var h = (int)Math.Round(_curH);
        if (w < 1 || h < 1) return;

        var x = _centerX - w / 2;
        var y = _displayY;

        if (!_hiddenToTray && (w != _lastWinW || h != _lastWinH || x != _lastWinX))
        {
            _lastWinW = w;
            _lastWinH = h;
            _lastWinX = x;
            WindowOverlay.MoveSize(this, x, y, w, h);
        }

        if (_velW == 0 && _velH == 0 &&
            Math.Abs(_curW - _targetW) < 0.01 &&
            Math.Abs(_curH - _targetH) < 0.01)
        {
            _curW = _targetW;
            _curH = _targetH;
            Notch.SetSize(_curW, _curH, Notch.IsExpanded);
            StopAnim();
        }
    }

    private static void Spring(ref double value, ref double vel, double target, double k, double d, double dt)
    {
        var force = -k * (value - target) - d * vel;
        vel += force * dt;
        value += vel * dt;
        if (Math.Abs(value - target) < 0.35 && Math.Abs(vel) < 0.4)
        {
            value = target;
            vel = 0;
        }
    }

    private static void Launch(string target)
    {
        try
        {
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch
        {
            // ignore launch failures
        }
    }

    private void ExitApp()
    {
        _tray.Dispose();
        Close();
    }

    private void Root_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Escape) return;
        if (Notch.IsExpanded) CollapseNotch();
        else HideToTray();
        e.Handled = true;
    }
}

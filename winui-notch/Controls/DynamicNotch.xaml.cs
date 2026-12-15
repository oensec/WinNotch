using System.Runtime.InteropServices.WindowsRuntime;
using DynamicNotch.Helpers;
using DynamicNotch.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage.Streams;
using Windows.UI;

namespace DynamicNotch.Controls;

public sealed partial class DynamicNotch : UserControl
{
    private readonly MediaService _media = new();
    private readonly BatteryMonitor _battery = new();
    private readonly QuietHoursService _quiet = new();
    private readonly WeatherService _weather = new();
    private readonly CollapsedLiveStateController _live;
    // EQ/panda only while music plays; live glance polls slowly when idle.
    private readonly DispatcherTimer _eqTimer = new() { Interval = TimeSpan.FromMilliseconds(50) };
    private readonly DispatcherTimer _liveTimer = new() { Interval = TimeSpan.FromSeconds(2) };

    private AccentPalette _palette = AccentPalette.Default;
    private byte[]? _lastThumb;
    private bool _expanded;
    private NotchMetrics _metrics = new();
    private double _width;
    private double _height;

    public NotchMetrics Metrics => _metrics;
    public double CollapsedWidth => _metrics.CollapsedWidth;
    public double CollapsedHeight => _metrics.CollapsedHeight;
    public double PeekWidth => _metrics.PeekWidth;
    public double PeekHeight => _metrics.PeekHeight;
    public double ExpandedWidth => _metrics.ExpandedWidth;
    public double ExpandedHeight => _metrics.ExpandedHeight;
    private double _lastShapeW = -1;
    private double _lastShapeH = -1;
    private PathGeometry? _shapeGeo;
    private LiveStateKind _lastKind = LiveStateKind.GlanceStack;

    public event Action<double>? CollapsedWidthHint;
    public QuietHoursService QuietHours => _quiet;
    public bool IsExpanded => _expanded;

    public DynamicNotch()
    {
        InitializeComponent();
        _width = _metrics.CollapsedWidth;
        _height = _metrics.CollapsedHeight;
        _live = new CollapsedLiveStateController(_media, _battery, _weather);

        ExpandedPanel.PreviousRequested += () => _media.Send(MediaCommand.Previous);
        ExpandedPanel.PlayPauseRequested += () => _media.Send(MediaCommand.PlayPause);
        ExpandedPanel.NextRequested += () => _media.Send(MediaCommand.Next);

        _media.Changed += () => DispatcherQueue.TryEnqueue(() =>
        {
            ApplyMedia();
            RefreshLiveState();
        });
        _battery.Changed += () => DispatcherQueue.TryEnqueue(() =>
        {
            RefreshLiveState();
            if (_expanded) ApplyHomeStatus();
        });
        _quiet.Changed += () => DispatcherQueue.TryEnqueue(RefreshLiveState);
        _weather.Changed += () => DispatcherQueue.TryEnqueue(() =>
        {
            RefreshLiveState();
            ApplyWeather();
        });

        _eqTimer.Tick += (_, _) => TickEq();
        // Do not start EQ until music is playing (saves CPU/RAM when idle).
        _liveTimer.Tick += (_, _) =>
        {
            RefreshLiveState();
            if (_expanded) ApplyHomeStatus();
            SyncTimers();
        };
        _liveTimer.Start();

        Unloaded += (_, _) =>
        {
            _eqTimer.Stop();
            _liveTimer.Stop();
            _media.Dispose();
            _weather.Dispose();
        };

        ApplyShape(force: true);
        _ = BootstrapAsync();
    }

    public void ApplyMetrics(NotchMetrics metrics)
    {
        _metrics = metrics;
        if (!_expanded)
            CollapsedWidthHint?.Invoke(metrics.CollapsedWidth);
    }

    private async Task BootstrapAsync()
    {
        _weather.Start();
        await _media.StartAsync();
        ApplyMedia();
        ApplyWeather();
        RefreshLiveState();
    }

    private void ApplyWeather()
    {
        ExpandedPanel.ApplyWeather(_weather.Snapshot);
        ApplyHomeStatus();
    }

    private void ApplyHomeStatus()
    {
        ExpandedPanel.ApplyHomeStatus(_battery.Snapshot());
    }

    public void SetSize(double width, double height, bool expanded)
    {
        var expandedChanged = _expanded != expanded;
        _width = width;
        _height = height;
        _expanded = expanded;

        Root.Width = width;
        Root.Height = height + MacNotchGeometry.TopSeal;
        ContentHost.Padding = MacNotchGeometry.ContentPadding(expanded);

        if (expandedChanged)
        {
            CollapsedView.Visibility = expanded ? Visibility.Collapsed : Visibility.Visible;
            ExpandedPanel.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
            if (expanded)
            {
                ExpandedPanel.RebuildWeek(_palette.AccentBrush);
                ApplyMedia();
                ApplyWeather();
                ApplyHomeStatus();
            }
            else
            {
                RefreshLiveState();
            }
            SyncTimers();
        }

        ApplyShape(force: expandedChanged);
    }

    public void Toggle()
    {
        if (_expanded) SetSize(CollapsedWidth, CollapsedHeight, false);
        else SetSize(ExpandedWidth, ExpandedHeight, true);
    }

    public void Collapse()
    {
        if (_expanded) SetSize(CollapsedWidth, CollapsedHeight, false);
    }

    private void ApplyShape(bool force = false)
    {
        if (!force &&
            Math.Abs(_width - _lastShapeW) < 0.5 &&
            Math.Abs(_height - _lastShapeH) < 0.5)
            return;

        var shapeH = _height + MacNotchGeometry.TopSeal;
        _lastShapeW = _width;
        _lastShapeH = shapeH;
        NotchShape.Width = _width;
        NotchShape.Height = shapeH;

        if (_shapeGeo is null)
        {
            _shapeGeo = MacNotchGeometry.Build(_width, shapeH, _expanded);
            NotchShape.Data = _shapeGeo;
            NotchShape.Fill = new SolidColorBrush(Color.FromArgb(255, 0, 0, 0));
        }
        else
        {
            MacNotchGeometry.Apply(_shapeGeo, _width, shapeH, _expanded);
        }
    }

    private void RefreshLiveState()
    {
        if (_expanded)
        {
            SyncTimers();
            return;
        }

        var state = _live.Resolve();
        _lastKind = state.Kind;

        var showMedia = state.Kind == LiveStateKind.Media;
        StateMedia.Visibility = showMedia ? Visibility.Visible : Visibility.Collapsed;
        StateGlance.Visibility = state.Kind == LiveStateKind.GlanceStack ? Visibility.Visible : Visibility.Collapsed;

        if (Math.Abs(_width - CollapsedWidth) > 0.5 && !_expanded)
            CollapsedWidthHint?.Invoke(CollapsedWidth);

        SyncTimers();

        if (showMedia) return;

        ApplyGlanceRow(Row1Glyph, Row1Title, state.Time);
        ApplyGlanceRow(Row2Glyph, Row2Title, state.Battery);
        ApplyGlanceRow(Row3Glyph, Row3Title, state.Third);
    }

    private void SyncTimers()
    {
        var playing = !_expanded && _lastKind == LiveStateKind.Media && _media.Snapshot.IsPlaying;

        // Fast live clock while playing; slow while idle glance.
        var liveMs = playing ? 800 : _expanded ? 1000 : 2000;
        var wantLive = TimeSpan.FromMilliseconds(liveMs);
        if (_liveTimer.Interval != wantLive)
            _liveTimer.Interval = wantLive;

        if (playing)
        {
            if (!_eqTimer.IsEnabled) _eqTimer.Start();
        }
        else if (_eqTimer.IsEnabled)
        {
            _eqTimer.Stop();
            ResetPandaPose();
        }
    }

    private void ResetPandaPose()
    {
        PandaBodyTransform.TranslateY = 0;
        PandaBodyTransform.Rotation = 0;
        PandaBodyTransform.ScaleX = 1;
        PandaBodyTransform.ScaleY = 1;
        PandaArmLRot.Angle = -25;
        PandaArmRRot.Angle = 25;
        PandaLegLRot.Angle = 0;
        PandaLegRRot.Angle = 0;
        Eq1.Height = 4;
        Eq2.Height = 6;
        Eq3.Height = 4;
    }

    private static void ApplyGlanceRow(FontIcon glyph, TextBlock title, GlanceRow row)
    {
        glyph.Glyph = row.Glyph;
        title.Text = row.Title;
        var brush = HexBrush(row.AccentHex);
        glyph.Foreground = brush;
        title.Foreground = brush;
    }

    private static SolidColorBrush HexBrush(string hex)
    {
        hex = hex.TrimStart('#');
        if (hex.Length != 6) return new SolidColorBrush(Color.FromArgb(255, 232, 232, 236));
        var r = Convert.ToByte(hex[..2], 16);
        var g = Convert.ToByte(hex[2..4], 16);
        var b = Convert.ToByte(hex[4..6], 16);
        return new SolidColorBrush(Color.FromArgb(255, r, g, b));
    }

    private void ApplyMedia()
    {
        var m = _media.Snapshot;
        ExpandedPanel.ApplyMedia(m, _width * 0.45);
        if (!ReferenceEquals(_lastThumb, m.ThumbnailBytes))
        {
            _lastThumb = m.ThumbnailBytes;
            _palette = AccentPalette.FromThumbnail(m.ThumbnailBytes);
            Eq1.Background = _palette.AccentBrush;
            Eq2.Background = new SolidColorBrush(Lighten(_palette.Accent, 0.2f));
            Eq3.Background = _palette.AccentBrush;
            _ = SetArtAsync(m.ThumbnailBytes);
            if (_expanded) ExpandedPanel.RebuildWeek(_palette.AccentBrush);
        }
        else if (m.ThumbnailBytes is null)
        {
            ClearArt();
        }
    }

    private async Task SetArtAsync(byte[]? bytes)
    {
        if (bytes is null || bytes.Length == 0)
        {
            ClearArt();
            return;
        }

        try
        {
            using var ms = new InMemoryRandomAccessStream();
            await ms.WriteAsync(bytes.AsBuffer());
            ms.Seek(0);
            var bmp = new BitmapImage();
            await bmp.SetSourceAsync(ms);
            ExpandedPanel.SetArt(bmp);
        }
        catch { ClearArt(); }
    }

    private void ClearArt()
    {
        ExpandedPanel.SetArt(null);
    }

    private void TickEq()
    {
        var playing = _media.Snapshot.IsPlaying && !_expanded && _lastKind == LiveStateKind.Media;
        var t = Environment.TickCount64 / 1000.0;

        Eq1.Height = Math.Clamp(playing ? 4 + 5 * Math.Abs(Math.Sin(t * 5.1)) : 4, 3, 12);
        Eq2.Height = Math.Clamp(playing ? 5 + 6 * Math.Abs(Math.Sin(t * 6.7 + 1.2)) : 6, 3, 12);
        Eq3.Height = Math.Clamp(playing ? 3 + 5 * Math.Abs(Math.Sin(t * 4.4 + 2.1)) : 4, 3, 12);

        // Live vector panda dance (arms / legs / bounce) — transparent, no image.
        if (playing)
        {
            var beat = Math.Sin(t * 9.5);
            var bounce = Math.Abs(Math.Sin(t * 9.5)) * 2.2;
            PandaBodyTransform.TranslateY = -bounce;
            PandaBodyTransform.Rotation = beat * 8.0;
            PandaBodyTransform.ScaleX = 1.0 - Math.Abs(beat) * 0.04;
            PandaBodyTransform.ScaleY = 1.0 + Math.Abs(beat) * 0.06;
            PandaArmLRot.Angle = -20 + beat * 38;
            PandaArmRRot.Angle = 20 - beat * 38;
            PandaLegLRot.Angle = beat * 18;
            PandaLegRRot.Angle = -beat * 18;
        }
        else
        {
            ResetPandaPose();
        }
    }

    private static Color Lighten(Color c, float amount)
    {
        byte Lift(byte v) => (byte)Math.Clamp(v + (255 - v) * amount, 0, 255);
        return Color.FromArgb(c.A, Lift(c.R), Lift(c.G), Lift(c.B));
    }
}

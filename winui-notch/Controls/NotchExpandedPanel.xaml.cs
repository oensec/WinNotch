using System.Diagnostics;
using DynamicNotch.Services;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.UI;

namespace DynamicNotch.Controls;

public sealed partial class NotchExpandedPanel : UserControl
{
    public event Action? PreviousRequested;
    public event Action? PlayPauseRequested;
    public event Action? NextRequested;

    private readonly DispatcherTimer _clockTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private bool _mediaActive;
    private string _greetingLine = "";
    private long _greetingUntilMs;
    private int _greetingIndex;

    public NotchExpandedPanel()
    {
        InitializeComponent();
        RebuildWeek();
        RefreshHomeClock(forceGreeting: true);
        SizeChanged += (_, _) => LayoutWeekStrip();
        _clockTimer.Tick += (_, _) => RefreshHomeClock();
        Loaded += (_, _) =>
        {
            RefreshHomeClock(forceGreeting: true);
            _clockTimer.Start();
        };
        Unloaded += (_, _) => _clockTimer.Stop();
    }

    public void ApplyMedia(MediaInfo m, double progressWidth)
    {
        _mediaActive = m.IsActive || m.IsPlaying;
        IdleHome.Visibility = _mediaActive ? Visibility.Collapsed : Visibility.Visible;
        MediaPane.Visibility = _mediaActive ? Visibility.Visible : Visibility.Collapsed;

        if (!_mediaActive)
        {
            RefreshHomeClock();
            return;
        }

        TitleText.Text = string.IsNullOrWhiteSpace(m.Title) ? "Nothing playing" : Truncate(m.Title, 26);
        ArtistText.Text = string.IsNullOrWhiteSpace(m.Artist)
            ? (m.IsActive ? m.AppLabel : "Start Spotify or any player")
            : Truncate(m.Artist, 28);
        AlbumText.Text = string.IsNullOrWhiteSpace(m.Album) ? "" : Truncate(m.Album, 28);
        PlayIcon.Glyph = m.IsPlaying ? "\uE769" : "\uE768";
        ProgressFill.Width = Math.Max(0, progressWidth * m.Progress01);
        AppBadge.Foreground = new SolidColorBrush(
            m.AppLabel.Contains("Spotify", StringComparison.OrdinalIgnoreCase)
                ? Color.FromArgb(255, 29, 185, 84)
                : Color.FromArgb(255, 250, 50, 80));
    }

    public void SetArt(BitmapImage? bmp)
    {
        ExpandedArt.Source = bmp;
        ExpandedArtFallback.Visibility = bmp is null ? Visibility.Visible : Visibility.Collapsed;
    }

    public void ApplyWeather(WeatherSnapshot weather)
    {
        HomeWeatherGlyph.Glyph = weather.Glyph;
        HomeWeatherText.Text = $"{weather.TempLabel} {weather.ShortCondition}";
        HomeWeatherGlyph.Foreground = AccentBrush(weather.AccentHex, Color.FromArgb(255, 255, 214, 10));
    }

    public void ApplyHomeStatus(BatterySnapshot battery)
    {
        if (battery.Percent >= 0)
        {
            HomeBatteryText.Text = $"{battery.Percent}%";
            HomeBatteryGlyph.Glyph = battery.IsCharging ? "\uE945" : "\uEBAE";
            HomeBatteryGlyph.Foreground = new SolidColorBrush(
                battery.IsCharging ? Color.FromArgb(255, 52, 199, 89)
                : battery.IsLow ? Color.FromArgb(255, 255, 69, 58)
                : Color.FromArgb(255, 200, 200, 208));
        }
        else
        {
            HomeBatteryText.Text = "—";
        }
    }

    public void RebuildWeek(Brush? selectedBrush = null)
    {
        var now = DateTime.Now;
        MonthLabel.Text = now.ToString("MMM");

        var names = new[] { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };
        var accent = selectedBrush ?? new SolidColorBrush(Color.FromArgb(255, 56, 128, 248));
        var selectedCorners = new CornerRadius(12, 12, 4, 4);

        WeekStripGrid.Children.Clear();
        WeekStripGrid.ColumnDefinitions.Clear();

        for (var i = 0; i < 5; i++)
            WeekStripGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        for (var i = -2; i <= 2; i++)
        {
            var col = i + 2;
            var day = now.AddDays(i);
            var selected = i == 0;

            var chip = new Border
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
                MinHeight = 48,
                Padding = new Thickness(2, 8, 2, 8),
                CornerRadius = selected ? selectedCorners : new CornerRadius(8),
                Background = selected
                    ? accent
                    : new SolidColorBrush(Color.FromArgb(0x0C, 0xFF, 0xFF, 0xFF))
            };
            Grid.SetColumn(chip, col);

            var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 3 };
            stack.Children.Add(new TextBlock
            {
                Text = names[(int)day.DayOfWeek],
                FontSize = 10,
                FontWeight = Microsoft.UI.Text.FontWeights.Medium,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Foreground = new SolidColorBrush(selected
                    ? Color.FromArgb(220, 255, 255, 255)
                    : Color.FromArgb(255, 110, 110, 118))
            });
            stack.Children.Add(new TextBlock
            {
                Text = day.Day.ToString(),
                FontSize = 15,
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center,
                Foreground = new SolidColorBrush(selected
                    ? Colors.White
                    : Color.FromArgb(255, 210, 210, 216))
            });

            chip.Child = stack;
            WeekStripGrid.Children.Add(chip);
        }

        LayoutWeekStrip();
    }

    private void RefreshHomeClock(bool forceGreeting = false)
    {
        var now = DateTime.Now;
        HomeClock.Text = now.ToString("HH:mm");
        HomeDate.Text = now.ToString("ddd, MMM d");

        var tick = Environment.TickCount64;
        if (forceGreeting || tick >= _greetingUntilMs || string.IsNullOrEmpty(_greetingLine))
        {
            var pool = BuildGreetingPool(now);
            if (forceGreeting) _greetingIndex = Random.Shared.Next(pool.Length);
            else _greetingIndex = (_greetingIndex + 1) % pool.Length;
            _greetingLine = pool[_greetingIndex];
            _greetingUntilMs = tick + 45_000;
        }
        GreetingText.Text = _greetingLine;
    }

    private static string[] BuildGreetingPool(DateTime now)
    {
        var name = GetFriendlyName();
        var hour = now.Hour;
        var day = now.DayOfWeek;

        var list = new List<string>(hour switch
        {
            >= 5 and < 12 =>
            [
                $"Hey {name}",
                "Ready when you are",
                "Fresh start",
                day is DayOfWeek.Monday ? "New week energy" : "Morning focus",
                "Coffee optional",
                $"What's first, {name}?"
            ],
            >= 12 and < 17 =>
            [
                $"Hey {name}",
                "Keep the flow",
                "Afternoon check-in",
                "One thing at a time",
                "Still going strong",
                $"You got this, {name}"
            ],
            >= 17 and < 21 =>
            [
                $"Hey {name}",
                "Ease into evening",
                "Wrap or unwind",
                "Nice work today",
                "Evening mode",
                $"Wind down, {name}"
            ],
            _ =>
            [
                $"Night, {name}",
                "Quiet hours",
                "Late focus",
                "Almost done",
                "Rest soon",
                "Low light mode"
            ]
        });

        if (day is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            list.Add("Weekend pace");
            list.Add($"Easy day, {name}");
            list.Add("No rush");
        }

        return list.ToArray();
    }

    private static string GetFriendlyName()
    {
        try
        {
            var raw = Environment.UserName?.Trim();
            if (string.IsNullOrWhiteSpace(raw)) return "there";

            // DOMAIN\user or email → last token
            if (raw.Contains('\\')) raw = raw[(raw.LastIndexOf('\\') + 1)..];
            if (raw.Contains('@')) raw = raw[..raw.IndexOf('@')];

            // split camel/snake/dot
            raw = raw.Replace('.', ' ').Replace('_', ' ').Replace('-', ' ');
            var first = raw.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
            if (first.Length == 0) return "there";
            if (first.Length == 1) return first.ToUpperInvariant();
            return char.ToUpperInvariant(first[0]) + first[1..].ToLowerInvariant();
        }
        catch
        {
            return "there";
        }
    }

    private void LayoutWeekStrip()
    {
        if (WeekStripGrid.ActualWidth <= 0) return;
        var cell = WeekStripGrid.ActualWidth / 5.0;
        var fontDay = cell < 32 ? 8.0 : 9.0;
        var fontNum = cell < 32 ? 12.0 : 14.0;

        foreach (var child in WeekStripGrid.Children)
        {
            if (child is not Border { Child: StackPanel stack }) continue;
            if (stack.Children.Count < 2) continue;
            if (stack.Children[0] is TextBlock day) day.FontSize = fontDay;
            if (stack.Children[1] is TextBlock num) num.FontSize = fontNum;
        }
    }

    private void Prev_Click(object sender, RoutedEventArgs e) => PreviousRequested?.Invoke();
    private void Play_Click(object sender, RoutedEventArgs e) => PlayPauseRequested?.Invoke();
    private void Next_Click(object sender, RoutedEventArgs e) => NextRequested?.Invoke();

    private void Explorer_Click(object sender, RoutedEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo("explorer.exe") { UseShellExecute = true }); }
        catch { /* ignore */ }
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo("ms-settings:") { UseShellExecute = true }); }
        catch { /* ignore */ }
    }

    private static SolidColorBrush AccentBrush(string hex, Color fallback)
    {
        try
        {
            hex = hex.TrimStart('#');
            if (hex.Length != 6) return new SolidColorBrush(fallback);
            return new SolidColorBrush(Color.FromArgb(
                255,
                Convert.ToByte(hex[..2], 16),
                Convert.ToByte(hex[2..4], 16),
                Convert.ToByte(hex[4..6], 16)));
        }
        catch { return new SolidColorBrush(fallback); }
    }

    private static string Truncate(string s, int max)
        => string.IsNullOrEmpty(s) || s.Length <= max ? s : s[..(max - 1)] + "…";
}

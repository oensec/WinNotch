namespace DynamicNotch.Services;

public enum LiveStateKind
{
    Media,
    GlanceStack
}

public sealed class GlanceRow
{
    public string Glyph { get; init; } = "";
    public string Title { get; init; } = "";
    public string AccentHex { get; init; } = "#E8E8EC";
}

public sealed class LiveState
{
    public LiveStateKind Kind { get; init; }
    public GlanceRow Time { get; init; } = new();
    public GlanceRow Battery { get; init; } = new();
    public GlanceRow Third { get; init; } = new();
}

/// <summary>
/// Priority: media → Time + Battery + Weather.
/// </summary>
public sealed class CollapsedLiveStateController
{
    private readonly MediaService _media;
    private readonly BatteryMonitor _battery;
    private readonly WeatherService _weather;

    public CollapsedLiveStateController(
        MediaService media,
        BatteryMonitor battery,
        WeatherService weather)
    {
        _media = media;
        _battery = battery;
        _weather = weather;
    }

    public LiveState Resolve()
    {
        var media = _media.Snapshot;
        if (media.IsPlaying || (media.IsActive && !string.IsNullOrWhiteSpace(media.Title)))
        {
            return new LiveState { Kind = LiveStateKind.Media };
        }

        var bat = _battery.Snapshot();
        var percent = bat.Percent >= 0 ? bat.Percent : 0;
        var charging = bat.IsCharging;
        var battTitle = bat.Percent < 0 ? "—%" : $"{percent}%";
        var battAccent = charging ? "#34C759" : bat.IsLow ? "#FF453A" : "#E8E8EC";
        var battGlyph = charging ? "\uE945" : "\uEBAE";

        var w = _weather.Snapshot;
        return new LiveState
        {
            Kind = LiveStateKind.GlanceStack,
            Time = new GlanceRow
            {
                Glyph = "\uE823",
                Title = DateTime.Now.ToString("HH:mm"),
                AccentHex = "#F2F2F4"
            },
            Battery = new GlanceRow
            {
                Glyph = battGlyph,
                Title = battTitle,
                AccentHex = battAccent
            },
            Third = new GlanceRow
            {
                Glyph = w.Glyph,
                Title = w.CollapsedLabel,
                AccentHex = w.AccentHex
            }
        };
    }
}

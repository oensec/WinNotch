using System.Text.Json;
using System.Text.Json.Serialization;

namespace DynamicNotch.Services;

public sealed class WeatherSnapshot
{
    public string City { get; init; } = "Local";
    public double TemperatureC { get; init; }
    public string Condition { get; init; } = "—";
    public string ShortCondition { get; init; } = "—";
    /// <summary>Segoe MDL2 Assets glyph for WinUI FontIcon.</summary>
    public string Glyph { get; init; } = "\uE706";
    public string AccentHex { get; init; } = "#FFD60A";
    public DateTime UpdatedUtc { get; init; } = DateTime.UtcNow;

    public string TempLabel => $"{Math.Round(TemperatureC):0}°";
    public string CollapsedLabel => $"{TempLabel} {ShortCondition}";
    public string ExpandedLabel => $"{TempLabel} · {Condition}";
}

public sealed class WeatherService : IDisposable
{
    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(8)
    };

    private readonly CancellationTokenSource _cts = new();
    private WeatherSnapshot _snapshot = new()
    {
        City = "Dhaka",
        TemperatureC = 28,
        Condition = "Clear",
        ShortCondition = "Clear",
        Glyph = "\uE706",
        AccentHex = "#FFD60A"
    };

    public event Action? Changed;

    public WeatherSnapshot Snapshot => _snapshot;

    public void Start() => _ = LoopAsync(_cts.Token);

    public void Dispose() => _cts.Cancel();

    private async Task LoopAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                var next = await FetchAsync(token);
                if (next is not null)
                {
                    _snapshot = next;
                    Changed?.Invoke();
                }
            }
            catch
            {
                // keep last good snapshot
            }

            try { await Task.Delay(TimeSpan.FromMinutes(15), token); }
            catch (TaskCanceledException) { break; }
        }
    }

    private static async Task<WeatherSnapshot?> FetchAsync(CancellationToken token)
    {
        // Dhaka default — Open-Meteo, no API key.
        const double lat = 23.8103;
        const double lon = 90.4125;
        var url =
            $"https://api.open-meteo.com/v1/forecast?latitude={lat}&longitude={lon}" +
            "&current=temperature_2m,weather_code&timezone=auto";

        using var stream = await Http.GetStreamAsync(url, token);
        var dto = await JsonSerializer.DeserializeAsync(stream, AppJsonContext.Default.OpenMeteoResponse, token);
        if (dto?.Current is null) return null;

        var mapped = MapCode(dto.Current.WeatherCode);
        return new WeatherSnapshot
        {
            City = "Dhaka",
            TemperatureC = dto.Current.Temperature2M,
            Condition = mapped.Condition,
            ShortCondition = mapped.Short,
            Glyph = mapped.Glyph,
            AccentHex = mapped.Accent,
            UpdatedUtc = DateTime.UtcNow
        };
    }

    private static (string Condition, string Short, string Glyph, string Accent) MapCode(int code) => code switch
    {
        0 => ("Clear", "Clear", "\uE706", "#FFD60A"),          // Sunny
        1 or 2 => ("Partly cloudy", "Cloud", "\uE708", "#A8D0FF"), // Cloudy
        3 => ("Overcast", "Cloud", "\uE753", "#9AA0A6"),
        45 or 48 => ("Fog", "Fog", "\uE753", "#B0B0B8"),
        51 or 53 or 55 => ("Drizzle", "Rain", "\uE9CA", "#64D2FF"),
        61 or 63 or 65 or 80 or 81 or 82 => ("Rain", "Rain", "\uE9CA", "#64D2FF"),
        71 or 73 or 75 or 85 or 86 => ("Snow", "Snow", "\uE9C5", "#E8F1FF"),
        95 or 96 or 99 => ("Storm", "Storm", "\uE9CA", "#BF5AF2"),
        _ => ("Local", "—", "\uE706", "#FFD60A")
    };

}

internal sealed class OpenMeteoResponse
{
    [JsonPropertyName("current")]
    public OpenMeteoCurrent? Current { get; set; }
}

internal sealed class OpenMeteoCurrent
{
    [JsonPropertyName("temperature_2m")]
    public double Temperature2M { get; set; }

    [JsonPropertyName("weather_code")]
    public int WeatherCode { get; set; }
}

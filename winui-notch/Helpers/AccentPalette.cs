using Microsoft.UI;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace DynamicNotch.Helpers;

public sealed class AccentPalette
{
    public Color Accent { get; init; } = Color.FromArgb(255, 90, 140, 255);
    public Color AccentSoft { get; init; } = Color.FromArgb(255, 60, 90, 170);
    public Color Pill { get; init; } = Color.FromArgb(255, 12, 12, 14);
    public Color TextPrimary { get; init; } = Colors.White;
    public Color TextSecondary { get; init; } = Color.FromArgb(255, 150, 150, 158);

    public SolidColorBrush AccentBrush => new(Accent);
    public SolidColorBrush AccentSoftBrush => new(AccentSoft);
    public SolidColorBrush PillBrush => new(Pill);

    public static AccentPalette Default { get; } = new();

    public static AccentPalette FromThumbnail(byte[]? jpegOrPng)
    {
        if (jpegOrPng is null || jpegOrPng.Length < 64) return Default;

        try
        {
            // Cheap average of mid-file bytes as a stand-in accent when full decode isn't ready yet.
            long r = 0, g = 0, b = 0;
            int samples = 0;
            for (int i = 40; i + 2 < jpegOrPng.Length && samples < 200; i += Math.Max(3, jpegOrPng.Length / 220))
            {
                r += jpegOrPng[i];
                g += jpegOrPng[i + 1];
                b += jpegOrPng[i + 2];
                samples++;
            }

            if (samples == 0) return Default;
            var rr = (byte)(r / samples);
            var gg = (byte)(g / samples);
            var bb = (byte)(b / samples);

            // Boost saturation/value so the pill accents feel lively.
            ToHsv(rr, gg, bb, out var h, out var s, out var v);
            s = Math.Clamp(s * 1.25f, 0.45f, 0.95f);
            v = Math.Clamp(Math.Max(v, 0.55f), 0.55f, 0.95f);
            FromHsv(h, s, v, out rr, out gg, out bb);

            var accent = Color.FromArgb(255, rr, gg, bb);
            FromHsv(h, s * 0.7f, v * 0.55f, out var sr, out var sg, out var sb);
            return new AccentPalette
            {
                Accent = accent,
                AccentSoft = Color.FromArgb(255, sr, sg, sb),
                Pill = Color.FromArgb(255, 10, 10, 12),
            };
        }
        catch
        {
            return Default;
        }
    }

    private static void ToHsv(byte r, byte g, byte b, out float h, out float s, out float v)
    {
        float rf = r / 255f, gf = g / 255f, bf = b / 255f;
        float max = Math.Max(rf, Math.Max(gf, bf));
        float min = Math.Min(rf, Math.Min(gf, bf));
        v = max;
        float d = max - min;
        s = max <= 0 ? 0 : d / max;
        if (d <= 0.0001f) { h = 0; return; }
        if (Math.Abs(max - rf) < 0.0001f) h = ((gf - bf) / d) % 6f;
        else if (Math.Abs(max - gf) < 0.0001f) h = (bf - rf) / d + 2f;
        else h = (rf - gf) / d + 4f;
        h *= 60f;
        if (h < 0) h += 360f;
    }

    private static void FromHsv(float h, float s, float v, out byte r, out byte g, out byte b)
    {
        float c = v * s;
        float x = c * (1 - Math.Abs(h / 60f % 2 - 1));
        float m = v - c;
        float rf, gf, bf;
        if (h < 60) { rf = c; gf = x; bf = 0; }
        else if (h < 120) { rf = x; gf = c; bf = 0; }
        else if (h < 180) { rf = 0; gf = c; bf = x; }
        else if (h < 240) { rf = 0; gf = x; bf = c; }
        else if (h < 300) { rf = x; gf = 0; bf = c; }
        else { rf = c; gf = 0; bf = x; }
        r = (byte)Math.Clamp((rf + m) * 255, 0, 255);
        g = (byte)Math.Clamp((gf + m) * 255, 0, 255);
        b = (byte)Math.Clamp((bf + m) * 255, 0, 255);
    }
}

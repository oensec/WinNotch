using Windows.Graphics;

namespace DynamicNotch.Helpers;

/// <summary>
/// Screen-aware notch sizes in XAML DIPs. Scales from a 1920-wide @ 100% DPI baseline
/// so 1366 laptops, 1080p, 1440p, 4K, and ultrawide all stay readable and centered.
/// </summary>
public sealed class NotchMetrics
{
    // Design baseline (DIPs) at ~1920×1080, 100% scaling.
    private const double RefDisplayWidthDip = 1920;
    private const double BaseCollapsedW = 228;
    private const double BaseCollapsedH = 30;
    private const double BasePeekW = 248;
    private const double BasePeekH = 36;
    private const double BaseExpandedW = 600;
    private const double BaseExpandedH = 168;

    public double DpiScale { get; private set; } = 1;
    public double LayoutScale { get; private set; } = 1;
    public double DisplayWidthDip { get; private set; } = RefDisplayWidthDip;

    public double CollapsedWidth { get; private set; } = BaseCollapsedW;
    public double CollapsedHeight { get; private set; } = BaseCollapsedH;
    public double PeekWidth { get; private set; } = BasePeekW;
    public double PeekHeight { get; private set; } = BasePeekH;
    public double ExpandedWidth { get; private set; } = BaseExpandedW;
    public double ExpandedHeight { get; private set; } = BaseExpandedH;

    public int ToPhysical(double dips) =>
        Math.Max(1, (int)Math.Round(dips * DpiScale));

    /// <summary>
    /// Recompute from the target monitor's outer bounds (physical px) and HWND DPI.
    /// </summary>
    public bool Update(RectInt32 displayPhysical, double dpiScale)
    {
        dpiScale = dpiScale <= 0 ? 1 : dpiScale;
        var widthDip = displayPhysical.Width / dpiScale;
        if (widthDip < 800) widthDip = 800;

        // Keep the island proportional but capped so ultrawide/4K don't grow a giant notch.
        var scale = Math.Clamp(widthDip / RefDisplayWidthDip, 0.78, 1.28);

        var collapsedW = Round(BaseCollapsedW * scale);
        var collapsedH = Round(BaseCollapsedH * scale);
        var peekW = Round(BasePeekW * scale);
        var peekH = Round(BasePeekH * scale);
        var expandedW = Round(BaseExpandedW * scale);
        var expandedH = Round(BaseExpandedH * scale);

        // Never wider than ~70% of the monitor (DIPs); leave side margin on small screens.
        var maxExpanded = Math.Max(320, widthDip * 0.70);
        expandedW = Math.Min(expandedW, Round(maxExpanded));

        // Tiny height floor so glance text stays usable on very small scales.
        collapsedH = Math.Max(26, collapsedH);
        peekH = Math.Max(30, peekH);
        expandedH = Math.Max(140, expandedH);

        var changed =
            Math.Abs(DpiScale - dpiScale) > 0.001 ||
            Math.Abs(LayoutScale - scale) > 0.001 ||
            Math.Abs(CollapsedWidth - collapsedW) > 0.5 ||
            Math.Abs(ExpandedWidth - expandedW) > 0.5 ||
            Math.Abs(ExpandedHeight - expandedH) > 0.5;

        DpiScale = dpiScale;
        LayoutScale = scale;
        DisplayWidthDip = widthDip;
        CollapsedWidth = collapsedW;
        CollapsedHeight = collapsedH;
        PeekWidth = peekW;
        PeekHeight = peekH;
        ExpandedWidth = expandedW;
        ExpandedHeight = expandedH;
        return changed;
    }

    private static double Round(double v) => Math.Round(v, 1);
}

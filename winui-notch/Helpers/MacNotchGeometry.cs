using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace DynamicNotch.Helpers;

/// <summary>
/// MacBook notch silhouette: flat top, concave ears, convex bottom.
/// Sized for a compact collapsed island (~156×30).
/// </summary>
public static class MacNotchGeometry
{
    public const int TopSeal = 2;

    private const double K = 0.55;

    public static double Shoulder(bool expanded) => expanded ? 22.0 : 9.0;

    public static double Bottom(bool expanded, double height, double shoulder)
    {
        var b = expanded ? 28.0 : Math.Max(12.0, height - shoulder - 1);
        return Math.Min(b, (height - shoulder) * 0.95);
    }

    public static PathGeometry Build(double width, double height, bool expanded)
    {
        var geo = new PathGeometry { FillRule = FillRule.Nonzero };
        Apply(geo, width, height, expanded);
        return geo;
    }

    public static void Apply(PathGeometry geo, double width, double height, bool expanded)
    {
        var t = Shoulder(expanded);
        t = Math.Min(t, width * 0.20);
        t = Math.Min(t, height * 0.42);

        var b = Bottom(expanded, height, t);
        b = Math.Min(b, (width - 2 * t) * 0.5);

        var w = width;
        var h = height;

        PathFigure fig;
        if (geo.Figures.Count == 1 && geo.Figures[0].Segments.Count == 8)
        {
            fig = geo.Figures[0];
        }
        else
        {
            geo.Figures.Clear();
            fig = new PathFigure { IsClosed = true, IsFilled = true };
            fig.Segments.Add(new LineSegment());
            fig.Segments.Add(new BezierSegment());
            fig.Segments.Add(new LineSegment());
            fig.Segments.Add(new BezierSegment());
            fig.Segments.Add(new LineSegment());
            fig.Segments.Add(new BezierSegment());
            fig.Segments.Add(new LineSegment());
            fig.Segments.Add(new BezierSegment());
            geo.Figures.Add(fig);
        }

        fig.StartPoint = new Point(0, 0);
        ((LineSegment)fig.Segments[0]).Point = new Point(w, 0);

        var rightEar = (BezierSegment)fig.Segments[1];
        rightEar.Point1 = new Point(w - t * K, 0);
        rightEar.Point2 = new Point(w - t, t * (1 - K));
        rightEar.Point3 = new Point(w - t, t);

        ((LineSegment)fig.Segments[2]).Point = new Point(w - t, h - b);

        var br = (BezierSegment)fig.Segments[3];
        br.Point1 = new Point(w - t, h - b * (1 - K));
        br.Point2 = new Point(w - t - b * (1 - K), h);
        br.Point3 = new Point(w - t - b, h);

        ((LineSegment)fig.Segments[4]).Point = new Point(t + b, h);

        var bl = (BezierSegment)fig.Segments[5];
        bl.Point1 = new Point(t + b * (1 - K), h);
        bl.Point2 = new Point(t, h - b * (1 - K));
        bl.Point3 = new Point(t, h - b);

        ((LineSegment)fig.Segments[6]).Point = new Point(t, t);

        var leftEar = (BezierSegment)fig.Segments[7];
        leftEar.Point1 = new Point(t, t * (1 - K));
        leftEar.Point2 = new Point(t * K, 0);
        leftEar.Point3 = new Point(0, 0);
    }

    public static Thickness ContentPadding(bool expanded)
    {
        var s = Shoulder(expanded);
        return expanded
            ? new Thickness(s + 8, TopSeal + 8, s + 8, 12)
            : new Thickness(s + 6, TopSeal + 2, s + 6, 5);
    }
}

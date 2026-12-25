using System.Globalization;
using System.Text;
using Wavelength.Core.Design;

namespace Wavelength.Core.Rendering;

public readonly record struct Point(double X, double Y);

/// <summary>Erzeugt SVG-Pfaddaten und wendet dabei die eingestellten Spiegelungen an.</summary>
public sealed class PathBuilder(DesignSettings settings)
{
    private readonly StringBuilder _data = new();

    public PathBuilder MoveTo(double x, double y)
    {
        return Append('M').AppendPoint(x, y);
    }

    public PathBuilder LineTo(double x, double y)
    {
        return Append('L').AppendPoint(x, y);
    }

    public PathBuilder CurveTo(double x1, double y1, double x2, double y2, double x, double y)
    {
        return Append('C').AppendPoint(x1, y1).AppendPoint(x2, y2).AppendPoint(x, y);
    }

    public PathBuilder Close()
    {
        return Append('Z');
    }

    public PathBuilder Segment(Point from, Point to)
    {
        return MoveTo(from.X, from.Y).LineTo(to.X, to.Y);
    }

    /// <summary>Geschlossener Kreis aus vier kubischen Bögen.</summary>
    public PathBuilder Circle(double x, double y, double radius)
    {
        const double handleFactor = 0.5522847498;
        var handle = radius * handleFactor;
        return MoveTo(x + radius, y)
            .CurveTo(x + radius, y + handle, x + handle, y + radius, x, y + radius)
            .CurveTo(x - handle, y + radius, x - radius, y + handle, x - radius, y)
            .CurveTo(x - radius, y - handle, x - handle, y - radius, x, y - radius)
            .CurveTo(x + handle, y - radius, x + radius, y - handle, x + radius, y)
            .Close();
    }

    /// <summary>Verbindet die Punkte geradlinig, beginnend an der aktuellen Position.</summary>
    public PathBuilder LinesThrough(IEnumerable<Point> points)
    {
        foreach (var point in points)
        {
            LineTo(point.X, point.Y);
        }

        return this;
    }

    /// <summary>
    /// Monotone kubische Interpolation (Fritsch-Carlson) ab dem ersten Punkt, der bereits die aktuelle
    /// Position sein muss. Schwingt nicht über und erfindet dadurch keine Ausschläge.
    /// </summary>
    public PathBuilder CurveThrough(IReadOnlyList<Point> points)
    {
        var tangents = MonotoneTangents(points);
        for (var i = 1; i < points.Count; i++)
        {
            var from = points[i - 1];
            var to = points[i];
            var third = (to.X - from.X) / 3;
            CurveTo(
                from.X + third, from.Y + tangents[i - 1] * third,
                to.X - third, to.Y - tangents[i] * third,
                to.X, to.Y);
        }

        return this;
    }

    public override string ToString()
    {
        return _data.ToString();
    }

    private static double[] MonotoneTangents(IReadOnlyList<Point> points)
    {
        var tangents = new double[points.Count];
        for (var i = 1; i < points.Count - 1; i++)
        {
            var before = Slope(points[i - 1], points[i]);
            var after = Slope(points[i], points[i + 1]);

            // Das harmonische Mittel hält die Kurve monoton; an Hoch- und Tiefpunkten ist sie waagerecht.
            tangents[i] = before * after > 0 ? 2 * before * after / (before + after) : 0;
        }

        return tangents;
    }

    private static double Slope(Point from, Point to)
    {
        return (to.Y - from.Y) / (to.X - from.X);
    }

    private PathBuilder Append(char command)
    {
        _data.Append(command);
        return this;
    }

    private PathBuilder AppendPoint(double x, double y)
    {
        if (_data[^1] is >= '0' and <= '9')
        {
            _data.Append(' ');
        }

        var mappedX = settings.FlipHorizontal ? DesignSettings.CanvasWidth - x : x;
        var mappedY = settings.FlipVertical ? settings.CanvasHeight - y : y;
        _data.Append(CultureInfo.InvariantCulture, $"{mappedX:0.##} {mappedY:0.##}");
        return this;
    }
}

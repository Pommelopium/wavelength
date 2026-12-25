using Wavelength.Core.Design;

namespace Wavelength.Core.Rendering;

/// <summary>Leitlinie einer Form, in gleichmäßige Abschnitte unterteilt und in die Zeichenfläche eingepasst.</summary>
public sealed class GuidePath
{
    private const int Segments = 600;
    private const int CustomSmoothingPasses = 3;
    private const int CustomSmoothingRadius = 8;

    /// <summary>Geschwungene Linie, solange noch nichts gezeichnet wurde.</summary>
    private static readonly Point[] DefaultCustomShape =
        [.. Enumerable.Range(0, 101).Select(i => new Point(i / 100.0 * 3, 0.45 * Math.Sin(i / 100.0 * 2 * Math.PI)))];

    private readonly Point[] _points;

    private GuidePath(Point[] points, bool closed)
    {
        _points = points;
        Closed = closed;
        Length = LengthOf(points);
    }

    public IReadOnlyList<Point> Points => _points;

    public bool Closed { get; }

    public double Length { get; }

    /// <param name="settings">Enthält die gewählte Form.</param>
    /// <param name="frame">Fläche, die die Leitlinie höchstens einnimmt.</param>
    public static GuidePath For(DesignSettings settings, Frame frame)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var closed = settings.Shape != ShapeKind.Custom;
        var outline = settings.Shape switch
        {
            ShapeKind.Heart => Trace(HeartAt),
            ShapeKind.Infinity => Trace(InfinityAt),
            _ => CustomOutline(settings.CustomShape),
        };
        return new GuidePath(Resample(Fit(outline, frame)), closed);
    }

    /// <summary>Punkt und nach links zeigende Normale, bei im Uhrzeigersinn laufenden Formen also nach außen.</summary>
    public (Point Position, Point Normal) At(double distance)
    {
        var position = Math.Clamp(distance / Length, 0, 1) * Segments;
        var index = Math.Min((int)position, Segments - 1);
        var from = _points[index];
        var to = _points[index + 1];
        var before = _points[Math.Max(0, index - 1)];
        var after = _points[Math.Min(Segments, index + 2)];
        var x = after.X - before.X;
        var y = after.Y - before.Y;
        var length = Math.Max(1e-9, Math.Sqrt(x * x + y * y));
        return (LineClipper.Between(from, to, position - index), new Point(y / length, -x / length));
    }

    /// <summary>
    /// Länge, bis zu der ein Strich in Richtung der Normalen näher an seinem Fußpunkt bleibt als an jeder
    /// anderen Stelle der Leitlinie. Bis dorthin kann er keinen anderen Strich kreuzen.
    /// </summary>
    /// <param name="distance">Lage des Fußpunkts auf der Leitlinie.</param>
    /// <param name="direction">1 = in Richtung der Normalen, -1 = entgegengesetzt.</param>
    /// <param name="ignoredDistance">Unmittelbare Umgebung des Fußpunkts, die nicht geprüft wird.</param>
    public double ClearanceAt(double distance, int direction, double ignoredDistance)
    {
        var (position, normal) = At(distance);
        var clearance = double.PositiveInfinity;
        for (var i = 0; i <= Segments; i++)
        {
            var along = Math.Abs(Length * i / Segments - distance);
            if (Closed)
            {
                along = Math.Min(along, Length - along);
            }

            var x = _points[i].X - position.X;
            var y = _points[i].Y - position.Y;
            var ahead = direction * (x * normal.X + y * normal.Y);
            if (along >= ignoredDistance && ahead > 1e-9)
            {
                clearance = Math.Min(clearance, (x * x + y * y) / (2 * ahead));
            }
        }

        return clearance;
    }

    private static Point HeartAt(double t)
    {
        var x = 16 * Math.Pow(Math.Sin(t), 3);
        var y = 13 * Math.Cos(t) - 5 * Math.Cos(2 * t) - 2 * Math.Cos(3 * t) - Math.Cos(4 * t);
        return new Point(x, -y);
    }

    private static Point InfinityAt(double t)
    {
        // Beginnt und endet am Kreuzungspunkt.
        var (sin, cos) = Math.SinCos(t - Math.PI / 2);
        var scale = 1 + sin * sin;
        return new Point(cos / scale, 1.15 * sin * cos / scale);
    }

    private static Point[] Trace(Func<double, Point> shape)
    {
        const int samples = 2000;
        return [.. Enumerable.Range(0, samples + 1).Select(i => shape(2 * Math.PI * i / samples))];
    }

    private static Point[] CustomOutline(IReadOnlyList<Point> drawn)
    {
        if (drawn.Count < 2 || LengthOf(drawn) < 1e-6)
        {
            return DefaultCustomShape;
        }

        // Zittern der Hand glätten, sonst stehen benachbarte Striche in verschiedene Richtungen.
        var points = Resample(drawn);
        for (var pass = 0; pass < CustomSmoothingPasses; pass++)
        {
            points = [.. points.Select((_, i) => AverageAround(points, i))];
        }

        return points;
    }

    private static Point AverageAround(Point[] points, int index)
    {
        // Zum Rand hin schmaler, damit Anfang und Ende liegen bleiben.
        var radius = Math.Min(CustomSmoothingRadius, Math.Min(index, points.Length - 1 - index));
        var window = points.AsSpan(index - radius, 2 * radius + 1);
        var x = 0.0;
        var y = 0.0;
        foreach (var point in window)
        {
            x += point.X;
            y += point.Y;
        }

        return new Point(x / window.Length, y / window.Length);
    }

    private static Point[] Fit(Point[] points, Frame frame)
    {
        var left = points.Min(point => point.X);
        var top = points.Min(point => point.Y);
        var width = points.Max(point => point.X) - left;
        var height = points.Max(point => point.Y) - top;
        var scale = Math.Min(frame.Width / Math.Max(width, 1e-9), frame.Height / Math.Max(height, 1e-9));
        var x = frame.X + (frame.Width - width * scale) / 2;
        var y = frame.Y + (frame.Height - height * scale) / 2;
        return [.. points.Select(point => new Point(x + (point.X - left) * scale, y + (point.Y - top) * scale))];
    }

    private static Point[] Resample(IReadOnlyList<Point> points)
    {
        var step = LengthOf(points) / Segments;
        var result = new Point[Segments + 1];
        var index = 1;
        var passed = 0.0;
        for (var i = 0; i < Segments; i++)
        {
            var target = i * step;
            while (index < points.Count - 1 && passed + Distance(points[index - 1], points[index]) < target)
            {
                passed += Distance(points[index - 1], points[index]);
                index++;
            }

            var section = Distance(points[index - 1], points[index]);
            var fraction = section > 0 ? Math.Clamp((target - passed) / section, 0, 1) : 0;
            result[i] = LineClipper.Between(points[index - 1], points[index], fraction);
        }

        result[Segments] = points[^1];
        return result;
    }

    private static double LengthOf(IReadOnlyList<Point> points)
    {
        return points.Zip(points.Skip(1), Distance).Sum();
    }

    private static double Distance(Point a, Point b)
    {
        var x = a.X - b.X;
        var y = a.Y - b.Y;
        return Math.Sqrt(x * x + y * y);
    }
}

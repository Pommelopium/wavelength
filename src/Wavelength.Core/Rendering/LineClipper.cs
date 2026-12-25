namespace Wavelength.Core.Rendering;

/// <summary>Sammelt die sichtbaren Teile einer von links nach rechts verlaufenden Linie.</summary>
/// <param name="minLength">Kürzere Teilstücke entfallen, sie wären nur als Fleck sichtbar.</param>
internal sealed class LineClipper(double minLength)
{
    private readonly List<List<Point>> _runs = [];
    private List<Point>? _current;

    /// <summary>
    /// Fügt eine Strecke hinzu. Sichtbar ist sie dort, wo der linear verlaufende Freiraum nicht negativ ist.
    /// </summary>
    public void Add(Point from, Point to, double clearanceFrom, double clearanceTo)
    {
        if (clearanceFrom < 0 && clearanceTo < 0)
        {
            _current = null;
            return;
        }

        var crossing = clearanceFrom / (clearanceFrom - clearanceTo);
        var start = clearanceFrom < 0 ? Between(from, to, crossing) : from;
        var end = clearanceTo < 0 ? Between(from, to, crossing) : to;
        if (_current is null || clearanceFrom < 0)
        {
            _current = [start];
            _runs.Add(_current);
        }

        _current.Add(end);
        if (clearanceTo < 0)
        {
            _current = null;
        }
    }

    public void AppendTo(PathBuilder path)
    {
        foreach (var run in _runs.Where(run => Distance(run[0], run[^1]) >= minLength))
        {
            path.MoveTo(run[0].X, run[0].Y).LinesThrough(run.Skip(1));
        }
    }

    public static Point Between(Point from, Point to, double fraction)
    {
        return new Point(from.X + (to.X - from.X) * fraction, from.Y + (to.Y - from.Y) * fraction);
    }

    private static double Distance(Point a, Point b)
    {
        return Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));
    }
}

using Wavelength.Core.Composition;
using Wavelength.Core.Design;

namespace Wavelength.Core.Rendering;

/// <summary>Ausschläge quer zu einer Leitlinie: Herz, Unendlichkeitszeichen oder eigene Zeichnung.</summary>
public sealed class ShapeRenderer : IWaveformRenderer
{
    /// <summary>Größter Ausschlag je Seite, als Anteil an der kürzeren Seite der Zeichenfläche.</summary>
    private const double ReachFraction = 0.14;

    /// <summary>Im Inneren von Bögen rücken die Striche zusammen, dafür bleibt die Hälfte der Strecke frei.</summary>
    private const double TattooDensity = 0.5;

    public int GetPointCount(DesignSettings settings, Frame frame)
    {
        return settings.Detail;
    }

    public double GetAvailableLength(DesignSettings settings, Frame frame)
    {
        return CreateGuide(settings, frame).Guide.Length * TattooDensity;
    }

    public IReadOnlyList<ScenePath> Render(WaveformSeries series, DesignSettings settings, Frame frame)
    {
        var (guide, reach) = CreateGuide(settings, frame);
        var pitch = guide.Length / series.Count;
        var spacing = settings.LineWidth + settings.MinGap;
        var bendShare = Math.Clamp(1 - spacing / pitch, 0.2, 0.9);
        var ignored = Math.Min(pitch * 0.75, guide.Length / 100);
        var minLength = settings.RoundCaps ? 0.02 : settings.LineWidth;
        var strokes = new PathBuilder(settings);

        for (var i = 0; i < series.Count; i++)
        {
            var distance = (i + 0.5) * pitch;
            var (position, normal) = guide.At(distance);
            var outside = guide.ClearanceAt(distance, 1, ignored);
            var inside = guide.ClearanceAt(distance, -1, ignored);

            // An Kreuzungen und Spitzen ist nur noch Platz für die Leitlinie selbst.
            if (Math.Min(outside, inside) < 2 * spacing)
            {
                continue;
            }

            var up = Math.Min(Limit(outside), reach * (settings.Symmetry switch
            {
                SymmetryMode.Natural => series.Upper[i],
                SymmetryMode.LowerOnly => 0,
                _ => series.Peak(i),
            }));
            var down = Math.Min(Limit(inside), reach * (settings.Symmetry switch
            {
                SymmetryMode.Natural => series.Lower[i],
                SymmetryMode.UpperOnly => 0,
                _ => series.Peak(i),
            }));
            var missing = Math.Max(0, minLength - up - down) / 2;
            strokes.Segment(Offset(up + missing), Offset(-down - missing));

            Point Offset(double amount)
            {
                return new Point(position.X + normal.X * amount, position.Y + normal.Y * amount);
            }
        }

        var paths = new List<ScenePath>();
        var data = strokes.ToString();
        if (data.Length > 0)
        {
            paths.Add(new ScenePath(data, false, settings.LineWidth, settings.RoundCaps));
        }

        if (settings.ShowBaseline || data.Length == 0)
        {
            paths.Add(CreateLine(settings, guide));
        }

        return paths;

        double Limit(double clearance)
        {
            return Math.Max(0, Math.Min(clearance * bendShare, clearance - spacing));
        }
    }

    private static (GuidePath Guide, double Reach) CreateGuide(DesignSettings settings, Frame frame)
    {
        var inner = frame.Inset(settings.LineWidth / 2);
        var reach = Math.Min(inner.Width, inner.Height) * ReachFraction * Math.Clamp(settings.AmplitudePercent, 0, 100) / 100;
        return (GuidePath.For(settings, inner.Inset(reach)), reach);
    }

    private static ScenePath CreateLine(DesignSettings settings, GuidePath guide)
    {
        var path = new PathBuilder(settings).MoveTo(guide.Points[0].X, guide.Points[0].Y);
        path.LinesThrough(guide.Points.Skip(1));
        if (guide.Closed)
        {
            path.Close();
        }

        return new ScenePath(path.ToString(), false, settings.LineWidth, settings.RoundCaps);
    }
}

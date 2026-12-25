using Wavelength.Core.Composition;
using Wavelength.Core.Design;

namespace Wavelength.Core.Rendering;

/// <summary>Ausschläge entlang einer Spirale, die wie eine Schallplattenrille von innen nach außen läuft.</summary>
public sealed class SpiralRenderer : IWaveformRenderer
{
    private const int GrooveSegmentsPerTurn = 90;

    public int GetPointCount(DesignSettings settings, Frame frame)
    {
        return settings.Detail;
    }

    public double GetAvailableLength(DesignSettings settings, Frame frame)
    {
        // Nach innen rücken benachbarte Striche zusammen, am stärksten am Anfang der Spirale.
        var layout = SpiralLayout.For(settings, frame);
        return layout.Length * (layout.StartRadius - layout.Reach) / layout.StartRadius;
    }

    public IReadOnlyList<ScenePath> Render(WaveformSeries series, DesignSettings settings, Frame frame)
    {
        var layout = SpiralLayout.For(settings, frame);
        var minLength = settings.RoundCaps ? 0.02 : settings.LineWidth;
        var path = new PathBuilder(settings);

        for (var i = 0; i < series.Count; i++)
        {
            var angle = layout.AngleAt(layout.Length * i / Math.Max(1, series.Count - 1));
            var reach = Math.Max(minLength / 2, series.Peak(i) * layout.Reach);
            path.Segment(layout.PointAt(angle, -reach), layout.PointAt(angle, reach));
        }

        var strokes = new ScenePath(path.ToString(), false, settings.LineWidth, settings.RoundCaps);
        return settings.ShowBaseline ? [strokes, CreateGroove(settings, layout)] : [strokes];
    }

    private static ScenePath CreateGroove(DesignSettings settings, SpiralLayout layout)
    {
        var segments = layout.Turns * GrooveSegmentsPerTurn;
        var points = Enumerable.Range(0, segments + 1)
            .Select(i => layout.PointAt(layout.SweepRadians * i / segments, 0))
            .ToList();
        var path = new PathBuilder(settings).MoveTo(points[0].X, points[0].Y).LinesThrough(points.Skip(1));
        return new ScenePath(path.ToString(), false, settings.LineWidth, settings.RoundCaps);
    }
}

using Wavelength.Core.Composition;
using Wavelength.Core.Design;

namespace Wavelength.Core.Rendering;

/// <summary>Eine einzige feine Linie, die abwechselnd nach oben und unten bis zur gemessenen Amplitude schwingt.</summary>
public sealed class MinimalistRenderer : IWaveformRenderer
{
    public int GetPointCount(DesignSettings settings, Frame frame)
    {
        return settings.Detail;
    }

    public IReadOnlyList<ScenePath> Render(WaveformSeries series, DesignSettings settings, Frame frame)
    {
        var inner = frame.Inset(settings.LineWidth / 2);
        var layout = AmplitudeLayout.Create(series, settings.Symmetry, settings.AmplitudePercent, inner);
        var step = inner.Width / (series.Count + 1);
        var points = new List<Point>(series.Count + 2) { new(inner.X, layout.Baseline) };

        for (var i = 0; i < series.Count; i++)
        {
            var offset = i % 2 == 0 ? -layout.Up[i] : layout.Down[i];
            points.Add(new Point(inner.X + (i + 1) * step, layout.Baseline + offset));
        }

        points.Add(new Point(inner.Right, layout.Baseline));

        var path = new PathBuilder(settings).MoveTo(inner.X, layout.Baseline).CurveThrough(points);
        var line = new ScenePath(path.ToString(), false, settings.LineWidth, settings.RoundCaps);
        return settings.ShowBaseline ? [line, Baseline.Straight(settings, inner, layout.Baseline)] : [line];
    }
}

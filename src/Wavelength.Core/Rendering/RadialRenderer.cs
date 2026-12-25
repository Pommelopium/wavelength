using Wavelength.Core.Composition;
using Wavelength.Core.Design;

namespace Wavelength.Core.Rendering;

/// <summary>Kreisförmige Anordnung, beginnend bei 12 Uhr im Uhrzeigersinn.</summary>
public sealed class RadialRenderer : IWaveformRenderer
{
    public int GetPointCount(DesignSettings settings, Frame frame)
    {
        return settings.Detail;
    }

    public double GetAvailableLength(DesignSettings settings, Frame frame)
    {
        var layout = RadialLayout.For(settings, frame);
        return layout.InnermostRadius * layout.SweepRadians;
    }

    public IReadOnlyList<ScenePath> Render(WaveformSeries series, DesignSettings settings, Frame frame)
    {
        var layout = RadialLayout.For(settings, frame);
        var minLength = settings.RoundCaps ? 0.02 : settings.LineWidth;
        var path = new PathBuilder(settings);

        for (var i = 0; i < series.Count; i++)
        {
            var angle = layout.AngleAt(i, series.Count);
            var outer = layout.BaseRadius + series.Peak(i) * layout.OutwardLength;
            var inner = layout.BaseRadius - series.Peak(i) * layout.InwardLength;
            var missing = Math.Max(0, minLength - (outer - inner)) / 2;
            path.Segment(layout.PointAt(angle, inner - missing), layout.PointAt(angle, outer + missing));
        }

        var rays = new ScenePath(path.ToString(), false, settings.LineWidth, settings.RoundCaps);
        return settings.ShowBaseline ? [rays, Baseline.Circular(settings, layout)] : [rays];
    }
}

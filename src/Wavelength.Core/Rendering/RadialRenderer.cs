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

    public IReadOnlyList<ScenePath> Render(WaveformSeries series, DesignSettings settings, Frame frame)
    {
        var layout = RadialLayout.For(settings, frame);
        var gap = 2 * Math.PI - layout.SweepRadians;
        var start = -Math.PI / 2 + gap / 2;

        // Beim geschlossenen Kreis darf der letzte Strahl nicht auf dem ersten liegen.
        var steps = gap > 0 ? Math.Max(1, series.Count - 1) : series.Count;
        var minLength = settings.RoundCaps ? 0.02 : settings.LineWidth;
        var path = new PathBuilder(settings);

        for (var i = 0; i < series.Count; i++)
        {
            var angle = start + layout.SweepRadians * i / steps;
            var outer = layout.BaseRadius + series.Peak(i) * layout.OutwardLength;
            var inner = layout.BaseRadius - series.Peak(i) * layout.InwardLength;
            var missing = Math.Max(0, minLength - (outer - inner)) / 2;
            AppendRay(angle, inner - missing, outer + missing);
        }

        var rays = new ScenePath(path.ToString(), false, settings.LineWidth, settings.RoundCaps);
        return settings.ShowBaseline ? [rays, Baseline.Circular(settings, layout, start)] : [rays];

        void AppendRay(double angle, double from, double to)
        {
            var (sin, cos) = Math.SinCos(angle);
            path.MoveTo(layout.CenterX + from * cos, layout.CenterY + from * sin)
                .LineTo(layout.CenterX + to * cos, layout.CenterY + to * sin);
        }
    }
}

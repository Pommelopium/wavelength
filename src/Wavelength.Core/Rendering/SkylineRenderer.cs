using Wavelength.Core.Composition;
using Wavelength.Core.Design;

namespace Wavelength.Core.Rendering;

/// <summary>Geschlossene Kontur aus rechtwinkligen Stufen, je Amplitude eine „Häuserfront“.</summary>
public sealed class SkylineRenderer : IWaveformRenderer
{
    public int GetPointCount(DesignSettings settings, Frame frame)
    {
        return settings.Detail;
    }

    public IReadOnlyList<ScenePath> Render(WaveformSeries series, DesignSettings settings, Frame frame)
    {
        var inner = frame.Inset(settings.LineWidth / 2);
        var layout = AmplitudeLayout.Create(series, settings.Symmetry, settings.AmplitudePercent, inner);
        var step = inner.Width / series.Count;
        var path = new PathBuilder(settings).MoveTo(inner.X, layout.Baseline);

        for (var i = 0; i < series.Count; i++)
        {
            var y = layout.Baseline - layout.Up[i];
            path.LineTo(inner.X + i * step, y).LineTo(inner.X + (i + 1) * step, y);
        }

        path.LineTo(inner.Right, layout.Baseline);
        if (layout.Down.Any(value => value > 0))
        {
            for (var i = series.Count - 1; i >= 0; i--)
            {
                var y = layout.Baseline + layout.Down[i];
                path.LineTo(inner.X + (i + 1) * step, y).LineTo(inner.X + i * step, y);
            }
        }

        path.Close();
        var contour = new ScenePath(path.ToString(), settings.Filled, settings.LineWidth, settings.RoundCaps);
        return settings.ShowBaseline ? [contour, Baseline.Straight(settings, inner, layout.Baseline)] : [contour];
    }
}

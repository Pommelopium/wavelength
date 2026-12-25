using Wavelength.Core.Composition;
using Wavelength.Core.Design;

namespace Wavelength.Core.Rendering;

/// <summary>Balken aus gleich großen, gestapelten Punkten oder Quadraten, wie eine Pegelanzeige.</summary>
public sealed class StackedDotsRenderer : IWaveformRenderer
{
    public int GetPointCount(DesignSettings settings, Frame frame)
    {
        return ColumnGrid.Count(settings, frame);
    }

    public IReadOnlyList<ScenePath> Render(WaveformSeries series, DesignSettings settings, Frame frame)
    {
        var inner = frame.Inset(settings.BarWidth / 2);
        var layout = AmplitudeLayout.Create(series, settings.Symmetry, settings.AmplitudePercent, inner);
        var pitch = ColumnGrid.Pitch(settings);

        // Ein Punkt ist ein kurzer Strich: mit runden Enden ein Kreis, mit geraden ein Quadrat.
        var halfLength = settings.RoundCaps ? 0.01 : settings.BarWidth / 2;
        var path = new PathBuilder(settings);
        var x = ColumnGrid.FirstCenter(settings, frame, series.Count);

        for (var i = 0; i < series.Count; i++)
        {
            var above = (int)(layout.Up[i] / pitch + 1e-9);
            var below = (int)(layout.Down[i] / pitch + 1e-9);
            for (var row = -above; row <= below; row++)
            {
                var y = layout.Baseline + row * pitch;
                path.MoveTo(x, y - halfLength).LineTo(x, y + halfLength);
            }

            x += pitch;
        }

        var dots = new ScenePath(path.ToString(), false, settings.BarWidth, settings.RoundCaps);
        return settings.ShowBaseline
            ? [dots, Baseline.Straight(settings, frame.Inset(settings.LineWidth / 2), layout.Baseline)]
            : [dots];
    }
}

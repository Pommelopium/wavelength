using Wavelength.Core.Composition;
using Wavelength.Core.Design;

namespace Wavelength.Core.Rendering;

/// <summary>Einzelne vertikale Balken. Ihre Anzahl ergibt sich aus Balkenbreite und -abstand.</summary>
public sealed class BarsRenderer : IWaveformRenderer
{
    public int GetPointCount(DesignSettings settings, Frame frame)
    {
        var count = (frame.Width + settings.BarGap) / (settings.BarWidth + settings.BarGap);
        return Math.Max(1, (int)(count + 1e-9));
    }

    public IReadOnlyList<ScenePath> Render(WaveformSeries series, DesignSettings settings, Frame frame)
    {
        var width = settings.BarWidth;
        var pitch = width + settings.BarGap;
        var inner = frame.Inset(settings.RoundCaps ? width / 2 : 0);
        var layout = AmplitudeLayout.Create(series, settings.Symmetry, settings.AmplitudePercent, inner);

        // Nicht teilbare Restbreite gleichmäßig auf beide Seiten verteilen.
        var used = series.Count * pitch - settings.BarGap;
        var x = frame.X + (frame.Width - used) / 2 + width / 2;
        var path = new PathBuilder(settings);

        for (var i = 0; i < series.Count; i++)
        {
            // Stille Stellen bleiben als Punkt sichtbar, damit der zeitliche Verlauf lesbar ist.
            var missing = Math.Max(0, MinLength(settings) - layout.Up[i] - layout.Down[i]) / 2;
            path.MoveTo(x, layout.Baseline - layout.Up[i] - missing)
                .LineTo(x, layout.Baseline + layout.Down[i] + missing);
            x += pitch;
        }

        var bars = new ScenePath(path.ToString(), false, width, settings.RoundCaps);
        return settings.ShowBaseline ? [bars, Baseline.Straight(settings, frame.Inset(settings.LineWidth / 2), layout.Baseline)] : [bars];
    }

    /// <summary>Canvas zeichnet Linien der Länge 0 nicht, auch nicht mit runden Enden.</summary>
    private static double MinLength(DesignSettings settings)
    {
        return settings.RoundCaps ? 0.02 : settings.BarWidth;
    }
}

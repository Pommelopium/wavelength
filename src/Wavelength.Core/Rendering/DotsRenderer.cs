using Wavelength.Core.Composition;
using Wavelength.Core.Design;

namespace Wavelength.Core.Rendering;

/// <summary>
/// Punktraster wie im Dotwork: Laute Stellen bekommen große Punkte, zum Rand der Hüllkurve hin
/// werden sie kleiner. Die Linienstärke bestimmt den kleinsten Punkt.
/// </summary>
public sealed class DotsRenderer : IWaveformRenderer
{
    /// <summary>Kreise mit Radius 0 würden nicht gezeichnet.</summary>
    private const double MinPathRadius = 0.05;

    public int GetPointCount(DesignSettings settings, Frame frame)
    {
        return ColumnGrid.Count(settings, frame);
    }

    public IReadOnlyList<ScenePath> Render(WaveformSeries series, DesignSettings settings, Frame frame)
    {
        var inner = frame.Inset(settings.BarWidth / 2);
        var layout = AmplitudeLayout.Create(series, settings.Symmetry, settings.AmplitudePercent, inner);
        var tallest = Math.Max(layout.Up.Max(), layout.Down.Max());
        var pitch = ColumnGrid.Pitch(settings);
        var smallest = Math.Min(settings.LineWidth, settings.BarWidth);
        var stroke = smallest;

        var path = new PathBuilder(settings);
        var x = ColumnGrid.FirstCenter(settings, frame, series.Count);
        for (var i = 0; i < series.Count; i++)
        {
            // Die mittlere Reihe bleibt auch bei Stille sichtbar, damit der zeitliche Verlauf lesbar ist.
            AppendDot(layout.Baseline, Math.Max(layout.Up[i], layout.Down[i]));
            for (var offset = pitch; offset < layout.Up[i]; offset += pitch)
            {
                AppendDot(layout.Baseline - offset, layout.Up[i] - offset);
            }

            for (var offset = pitch; offset < layout.Down[i]; offset += pitch)
            {
                AppendDot(layout.Baseline + offset, layout.Down[i] - offset);
            }

            x += pitch;
        }

        var dots = new ScenePath(path.ToString(), true, stroke, true);
        return settings.ShowBaseline
            ? [dots, Baseline.Straight(settings, frame.Inset(settings.LineWidth / 2), layout.Baseline)]
            : [dots];

        void AppendDot(double y, double remaining)
        {
            // Die Wurzel macht die Punktfläche statt des Durchmessers proportional zur Lautstärke.
            var level = tallest > 0 ? Math.Sqrt(remaining / tallest) : 0;
            var diameter = Math.Max(smallest, settings.BarWidth * level);
            path.Circle(x, y, Math.Max(MinPathRadius, (diameter - stroke) / 2));
        }
    }
}

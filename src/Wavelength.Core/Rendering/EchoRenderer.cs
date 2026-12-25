using Wavelength.Core.Composition;
using Wavelength.Core.Design;

namespace Wavelength.Core.Rendering;

/// <summary>
/// Hüllkurve mit Echolinien, die nach außen immer flacher werden. Jede Linie liegt zwischen Hüllkurve
/// und einer geraden Außenlinie, deshalb können sich die Linien nicht kreuzen.
/// </summary>
public sealed class EchoRenderer : IWaveformRenderer
{
    /// <summary>Anteil der Höhe, den die Hüllkurve selbst nutzt; der Rest gehört den Echos.</summary>
    private const double CoreShare = 0.55;

    public int GetPointCount(DesignSettings settings, Frame frame)
    {
        return settings.Detail;
    }

    public IReadOnlyList<ScenePath> Render(WaveformSeries series, DesignSettings settings, Frame frame)
    {
        var inner = frame.Inset(settings.LineWidth / 2);
        var layout = AmplitudeLayout.Create(series, settings.Symmetry, settings.AmplitudePercent, inner);
        var core = new PathBuilder(settings).MoveTo(inner.X, layout.Baseline);
        core.CurveThrough(LineAt(layout.Up, -1, 0));
        core.CurveThrough([.. LineAt(layout.Down, 1, 0).Reverse()]).Close();

        var echoes = new PathBuilder(settings);
        var count = AppendEchoes(layout.Up, -1) + AppendEchoes(layout.Down, 1);
        var paths = new List<ScenePath>
        {
            new(core.ToString(), settings.Filled, settings.LineWidth, settings.RoundCaps),
        };
        if (count > 0)
        {
            paths.Add(new ScenePath(echoes.ToString(), false, settings.LineWidth, settings.RoundCaps));
        }

        if (settings.ShowBaseline)
        {
            paths.Add(Baseline.Straight(settings, inner, layout.Baseline));
        }

        return paths;

        int AppendEchoes(IReadOnlyList<double> amplitudes, int direction)
        {
            // Am engsten liegen die Linien über der lautesten Stelle.
            var room = amplitudes.Max() * (1 - CoreShare);
            var lines = Math.Min(settings.LineCount, (int)(room / (settings.LineWidth + settings.MinGap)));
            for (var line = 1; line <= lines; line++)
            {
                var points = LineAt(amplitudes, direction, (double)line / lines);
                echoes.MoveTo(points[0].X, points[0].Y).CurveThrough(points);
            }

            return lines;
        }

        // flatness: 0 = Hüllkurve, 1 = gerade Außenlinie
        Point[] LineAt(IReadOnlyList<double> amplitudes, int direction, double flatness)
        {
            var outside = amplitudes.Max() * flatness;
            var step = inner.Width / (amplitudes.Count + 1);
            return
            [
                PointFor(0, 0),
                .. amplitudes.Select((value, i) => PointFor(i + 1, value)),
                PointFor(amplitudes.Count + 1, 0),
            ];

            Point PointFor(int index, double value)
            {
                var height = value * CoreShare * (1 - flatness) + outside;
                return new Point(inner.X + index * step, layout.Baseline + direction * height);
            }
        }
    }
}

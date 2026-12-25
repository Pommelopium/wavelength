using Wavelength.Core.Composition;
using Wavelength.Core.Design;

namespace Wavelength.Core.Rendering;

/// <summary>
/// Zusammenhängende Kontur um die Hüllkurve. Deckt Classic (geradlinig), Organic (fließend)
/// und Single-Sided (nur oberhalb der Grundlinie) ab.
/// </summary>
public sealed class ContourRenderer(bool curved, bool singleSided) : IWaveformRenderer
{
    public int GetPointCount(DesignSettings settings, Frame frame)
    {
        return settings.Detail;
    }

    public IReadOnlyList<ScenePath> Render(WaveformSeries series, DesignSettings settings, Frame frame)
    {
        var inner = frame.Inset(settings.LineWidth / 2);
        var symmetry = singleSided ? SymmetryMode.UpperOnly : settings.Symmetry;
        var layout = AmplitudeLayout.Create(series, symmetry, settings.AmplitudePercent, inner);
        var path = new PathBuilder(settings).MoveTo(inner.X, layout.Baseline);

        AppendSide(path, layout, inner, upperSide: true);

        // Eine offene Kontur läuft bei Schmuckketten in die Grundlinie aus, statt sie zu verdoppeln.
        if (singleSided && !settings.Filled)
        {
            return WithBaseline(new ScenePath(path.ToString(), false, settings.LineWidth, settings.RoundCaps));
        }

        AppendSide(path, layout, inner, upperSide: false);
        path.Close();
        return WithBaseline(new ScenePath(path.ToString(), settings.Filled, settings.LineWidth, settings.RoundCaps));

        IReadOnlyList<ScenePath> WithBaseline(ScenePath contour)
        {
            return settings.ShowBaseline
                ? [contour, Baseline.Straight(settings, inner, layout.Baseline)]
                : [contour];
        }
    }

    private void AppendSide(PathBuilder path, AmplitudeLayout layout, Frame frame, bool upperSide)
    {
        var amplitudes = upperSide ? layout.Up : layout.Down;
        var direction = upperSide ? -1 : 1;
        var points = new List<Point>(amplitudes.Count + 2) { new(frame.X, layout.Baseline) };

        if (amplitudes.Any(value => value > 0))
        {
            // Beide Enden laufen auf der Grundlinie aus; die Messwerte liegen gleichmäßig dazwischen.
            var step = frame.Width / (amplitudes.Count + 1);
            points.AddRange(amplitudes.Select((value, i) =>
                new Point(frame.X + (i + 1) * step, layout.Baseline + direction * value)));
        }

        points.Add(new Point(frame.Right, layout.Baseline));
        if (!upperSide)
        {
            points.Reverse();
        }

        if (curved)
        {
            path.CurveThrough(points);
        }
        else
        {
            path.LinesThrough(points.Skip(1));
        }
    }
}

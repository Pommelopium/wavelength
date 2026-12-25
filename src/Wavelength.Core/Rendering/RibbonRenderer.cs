using Wavelength.Core.Composition;
using Wavelength.Core.Design;

namespace Wavelength.Core.Rendering;

/// <summary>
/// Zwei Linien, die sich nach jeder Amplitude auf der Grundlinie kreuzen. Gefüllt wird jede zweite
/// Schlaufe, dadurch entsteht der Eindruck eines verdrehten Bands mit Vorder- und Rückseite.
/// </summary>
public sealed class RibbonRenderer : IWaveformRenderer
{
    // Kubische Näherung einer Viertelsinuswelle.
    private const double NodeHandleX = 0.32613;
    private const double NodeHandleY = 0.51229;
    private const double PeakHandleX = 0.36191;

    public int GetPointCount(DesignSettings settings, Frame frame)
    {
        return settings.Detail;
    }

    public IReadOnlyList<ScenePath> Render(WaveformSeries series, DesignSettings settings, Frame frame)
    {
        var inner = frame.Inset(settings.LineWidth / 2);
        var layout = AmplitudeLayout.Create(series, settings.Symmetry, settings.AmplitudePercent, inner);
        var width = inner.Width / series.Count;
        var strands = new PathBuilder(settings);
        AppendStrand(startsUp: true);
        AppendStrand(startsUp: false);

        var paths = new List<ScenePath>();
        if (settings.Filled)
        {
            var loops = new PathBuilder(settings);
            for (var i = 0; i < series.Count; i += 2)
            {
                loops.MoveTo(inner.X + i * width, layout.Baseline);
                AppendArc(loops, i, up: true, forward: true);
                AppendArc(loops, i, up: false, forward: false);
                loops.Close();
            }

            paths.Add(new ScenePath(loops.ToString(), true, settings.LineWidth, settings.RoundCaps));
        }

        paths.Add(new ScenePath(strands.ToString(), false, settings.LineWidth, settings.RoundCaps));
        if (settings.ShowBaseline)
        {
            paths.Add(Baseline.Straight(settings, inner, layout.Baseline));
        }

        return paths;

        void AppendStrand(bool startsUp)
        {
            strands.MoveTo(inner.X, layout.Baseline);
            for (var i = 0; i < series.Count; i++)
            {
                AppendArc(strands, i, up: i % 2 == 0 == startsUp, forward: true);
            }
        }

        void AppendArc(PathBuilder path, int index, bool up, bool forward)
        {
            var height = up ? -layout.Up[index] : layout.Down[index];
            var direction = up ? -1 : 1;
            var left = inner.X + index * width;
            var from = forward ? left : left + width;
            var to = forward ? left + width : left;
            var half = (to - from) / 2;
            var y = layout.Baseline;
            var fromSlope = direction * NodeSlope(forward ? index : index + 1) * NodeHandleY;
            var toSlope = direction * NodeSlope(forward ? index + 1 : index) * NodeHandleY;

            path.CurveTo(
                from + half * NodeHandleX, y + fromSlope,
                from + half * (1 - PeakHandleX), y + height,
                from + half, y + height);
            path.CurveTo(
                from + half * (1 + PeakHandleX), y + height,
                to - half * NodeHandleX, y + toSlope,
                to, y);
        }

        // Beide Nachbarn nutzen dieselbe Steigung, sonst hätten die Linien an der Kreuzung einen Knick.
        double NodeSlope(int node)
        {
            return Math.Min(LoopHeight(Math.Max(0, node - 1)), LoopHeight(Math.Min(series.Count - 1, node)));
        }

        double LoopHeight(int index)
        {
            return Math.Min(layout.Up[index], layout.Down[index]);
        }
    }
}

using Wavelength.Core.Composition;
using Wavelength.Core.Design;

namespace Wavelength.Core.Rendering;

/// <summary>
/// Eine durchgehende Linie: außen ein stilisierter Herzschlag, dazwischen die Aufnahme.
/// Nur der mittlere Teil ist gemessen, die beiden Herzschläge sind Gestaltung.
/// </summary>
public sealed class HeartbeatRenderer : IWaveformRenderer
{
    /// <summary>Anteil der Breite, den die Aufnahme einnimmt.</summary>
    private const double RecordingShare = 0.56;

    /// <summary>Verlauf eines Herzschlags: Lage innerhalb des Abschnitts und Ausschlag nach oben.</summary>
    private static readonly (double Position, double Level)[] Beat =
    [
        (0.16, 0), (0.23, 0.12), (0.30, 0), (0.37, 0), (0.42, -0.14), (0.50, 0.85),
        (0.58, -0.4), (0.64, 0), (0.71, 0), (0.79, 0.2), (0.87, 0), (1, 0),
    ];

    public int GetPointCount(DesignSettings settings, Frame frame)
    {
        return settings.Detail;
    }

    public double GetAvailableLength(DesignSettings settings, Frame frame)
    {
        return frame.Inset(settings.LineWidth / 2).Width * RecordingShare;
    }

    public IReadOnlyList<ScenePath> Render(WaveformSeries series, DesignSettings settings, Frame frame)
    {
        var inner = frame.Inset(settings.LineWidth / 2);
        var layout = AmplitudeLayout.Create(series, settings.Symmetry, settings.AmplitudePercent, inner);
        var recordingWidth = inner.Width * RecordingShare;
        var beatWidth = (inner.Width - recordingWidth) / 2;
        var recordingStart = inner.X + beatWidth;
        var step = recordingWidth / (series.Count + 1);
        var highest = layout.Up.Max();
        var lowest = layout.Down.Max();

        var path = new PathBuilder(settings).MoveTo(inner.X, layout.Baseline);
        AppendBeat(inner.X);
        for (var i = 0; i < series.Count; i++)
        {
            var offset = i % 2 == 0 ? -layout.Up[i] : layout.Down[i];
            path.LineTo(recordingStart + (i + 1) * step, layout.Baseline + offset);
        }

        path.LineTo(recordingStart + recordingWidth, layout.Baseline);
        AppendBeat(recordingStart + recordingWidth);

        var line = new ScenePath(path.ToString(), false, settings.LineWidth, settings.RoundCaps);
        return settings.ShowBaseline ? [line, Baseline.Straight(settings, inner, layout.Baseline)] : [line];

        void AppendBeat(double start)
        {
            foreach (var (position, level) in Beat)
            {
                var height = level * (level > 0 ? highest : lowest);
                path.LineTo(start + position * beatWidth, layout.Baseline - height);
            }
        }
    }
}

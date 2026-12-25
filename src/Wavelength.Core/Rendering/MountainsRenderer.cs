using Wavelength.Core.Composition;
using Wavelength.Core.Design;

namespace Wavelength.Core.Rendering;

/// <summary>
/// Die Aufnahme läuft wie ein Text zeilenweise von oben nach unten; jede Zeile ist eine Bergkette.
/// Verdeckte Teile werden berechnet statt übermalt, damit der Hintergrund transparent bleiben kann.
/// </summary>
public sealed class MountainsRenderer : IWaveformRenderer
{
    /// <summary>Höhe des höchsten Gipfels, gemessen in Zeilenabständen.</summary>
    private const double MaxOverlap = 4;

    /// <summary>Anteil der Breite, über den eine Kette an jeder Seite ausläuft.</summary>
    private const double FadeShare = 0.18;

    public int GetPointCount(DesignSettings settings, Frame frame)
    {
        return settings.Detail * RowCount(settings, frame);
    }

    public IReadOnlyList<ScenePath> Render(WaveformSeries series, DesignSettings settings, Frame frame)
    {
        var inner = frame.Inset(settings.LineWidth / 2);
        var rows = RowCount(settings, frame);
        var perRow = Math.Max(1, series.Count / rows);
        var overlap = Overlap(settings);
        var pitch = inner.Height / (rows - 1 + overlap);
        var step = inner.Width / (perRow + 1);
        var spacing = settings.LineWidth + settings.MinGap;
        var horizon = Enumerable.Repeat(double.PositiveInfinity, perRow + 2).ToArray();
        var path = new PathBuilder(settings);

        // Von vorn nach hinten: Sichtbar ist nur, was über alle vorderen Ketten hinausragt.
        for (var row = rows - 1; row >= 0; row--)
        {
            var baseline = inner.Bottom - (rows - 1 - row) * pitch;
            var points = Enumerable.Range(0, perRow + 2)
                .Select(i => new Point(inner.X + i * step, baseline - HeightAt(row, i - 1)))
                .ToArray();
            var clipper = new LineClipper(settings.LineWidth);
            for (var i = 1; i < points.Length; i++)
            {
                clipper.Add(points[i - 1], points[i], Clearance(i - 1), Clearance(i));
            }

            clipper.AppendTo(path);
            for (var i = 0; i < points.Length; i++)
            {
                horizon[i] = Math.Min(horizon[i], points[i].Y);
            }

            double Clearance(int index)
            {
                // Ohne Vordergrund ist alles sichtbar; unendliche Werte ließen sich nicht interpolieren.
                return Math.Min(horizon[index] - spacing - points[index].Y, inner.Height + 1);
            }
        }

        return [new ScenePath(path.ToString(), false, settings.LineWidth, settings.RoundCaps)];

        double HeightAt(int row, int column)
        {
            var index = row * perRow + column;
            return column >= 0 && column < perRow && index < series.Count ? series.Peak(index) * Fade(column) * overlap * pitch : 0;
        }

        // Zeilen enden oft mitten in einer Silbe; ohne Auslaufen stünde dort eine senkrechte Wand.
        double Fade(int column)
        {
            var toEdge = Math.Min(column + 1, perRow - column) / (double)(perRow + 1);
            return toEdge >= FadeShare ? 1 : (1 - Math.Cos(Math.PI * toEdge / FadeShare)) / 2;
        }
    }

    private static double Overlap(DesignSettings settings)
    {
        return MaxOverlap * Math.Clamp(settings.AmplitudePercent, 1, 100) / 100;
    }

    private static int RowCount(DesignSettings settings, Frame frame)
    {
        // Leere Zeilen dürfen einander nicht näher kommen als der Mindestabstand.
        var height = frame.Inset(settings.LineWidth / 2).Height;
        var limit = (int)(height / (settings.LineWidth + settings.MinGap + 0.02) + 1 - Overlap(settings));
        return Math.Max(1, Math.Min(settings.LineCount, limit));
    }
}

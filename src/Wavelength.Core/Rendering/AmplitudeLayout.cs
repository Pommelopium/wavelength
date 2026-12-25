using Wavelength.Core.Composition;
using Wavelength.Core.Design;

namespace Wavelength.Core.Rendering;

/// <summary>
/// Rechnet normierte Amplituden in Zeichnungseinheiten um und legt die Grundlinie so,
/// dass die Wellenform vertikal mittig in der Zeichenfläche sitzt.
/// </summary>
public sealed class AmplitudeLayout
{
    private AmplitudeLayout(double baseline, double[] up, double[] down)
    {
        Baseline = baseline;
        Up = up;
        Down = down;
    }

    public double Baseline { get; }

    public IReadOnlyList<double> Up { get; }

    public IReadOnlyList<double> Down { get; }

    public static AmplitudeLayout Create(
        WaveformSeries series,
        SymmetryMode symmetry,
        double amplitudePercent,
        Frame frame)
    {
        ArgumentNullException.ThrowIfNull(series);

        var up = new double[series.Count];
        var down = new double[series.Count];
        for (var i = 0; i < series.Count; i++)
        {
            up[i] = symmetry switch
            {
                SymmetryMode.Natural => series.Upper[i],
                SymmetryMode.LowerOnly => 0,
                _ => series.Peak(i),
            };
            down[i] = symmetry switch
            {
                SymmetryMode.Natural => series.Lower[i],
                SymmetryMode.UpperOnly => 0,
                _ => series.Peak(i),
            };
        }

        var maxUp = up.DefaultIfEmpty(0).Max();
        var maxDown = down.DefaultIfEmpty(0).Max();
        var extent = maxUp + maxDown;
        var scale = extent > 0 ? frame.Height * Math.Clamp(amplitudePercent, 0, 100) / 100 / extent : 0;
        for (var i = 0; i < series.Count; i++)
        {
            up[i] *= scale;
            down[i] *= scale;
        }

        var baseline = frame.Y + frame.Height / 2 + (maxUp - maxDown) * scale / 2;
        return new AmplitudeLayout(baseline, up, down);
    }
}

using Wavelength.Core.Composition;
using Wavelength.Core.Design;

namespace Wavelength.Core.Rendering;

/// <summary>Umriss der Hüllkurve mit diagonaler Schraffur statt einer Füllung.</summary>
public sealed class HatchingRenderer : IWaveformRenderer
{
    public int GetPointCount(DesignSettings settings, Frame frame)
    {
        return settings.Detail;
    }

    public IReadOnlyList<ScenePath> Render(WaveformSeries series, DesignSettings settings, Frame frame)
    {
        var inner = frame.Inset(settings.LineWidth / 2);
        var layout = AmplitudeLayout.Create(series, settings.Symmetry, settings.AmplitudePercent, inner);
        double[] up = [0, .. layout.Up, 0];
        double[] down = [0, .. layout.Down, 0];
        var step = inner.Width / (up.Length - 1);

        var contour = new PathBuilder(settings).MoveTo(inner.X, layout.Baseline);
        contour.LinesThrough(up.Select((value, i) => new Point(inner.X + i * step, layout.Baseline - value)).Skip(1));
        if (down.Any(value => value > 0))
        {
            contour.LinesThrough(down.Select((value, i) => new Point(inner.X + i * step, layout.Baseline + value)).Reverse().Skip(1));
        }

        contour.Close();
        var paths = new List<ScenePath>
        {
            new(contour.ToString(), false, settings.LineWidth, settings.RoundCaps),
        };

        var hatching = CreateHatching();
        if (hatching.Length > 0)
        {
            paths.Add(new ScenePath(hatching, false, settings.LineWidth, settings.RoundCaps));
        }

        if (settings.ShowBaseline)
        {
            paths.Add(Baseline.Straight(settings, inner, layout.Baseline));
        }

        return paths;

        string CreateHatching()
        {
            var path = new PathBuilder(settings);
            var reachUp = up.Max();
            var reachDown = down.Max();

            // Linien unter 45 Grad: waagerecht gemessen liegen sie um den Faktor √2 weiter auseinander.
            var pitch = (settings.BarGap + settings.LineWidth) * Math.Sqrt(2);
            for (var origin = inner.X - reachUp + pitch / 2; origin < inner.Right + reachDown; origin += pitch)
            {
                // origin ist der Schnittpunkt mit der Grundlinie, nach rechts steigt die Linie an.
                var clipper = new LineClipper(settings.LineWidth);
                var first = Math.Max(0, (int)((origin - reachDown - inner.X) / step));
                var last = Math.Min(up.Length - 2, (int)((origin + reachUp - inner.X) / step));
                for (var i = first; i <= last; i++)
                {
                    AppendSection(clipper, origin, i);
                }

                clipper.AppendTo(path);
            }

            return path.ToString();
        }

        void AppendSection(LineClipper clipper, double origin, int index)
        {
            var left = inner.X + index * step - origin;
            var right = left + step;

            // Oberhalb der Grundlinie begrenzt die obere, unterhalb die untere Hüllkurve.
            if (left < 0 && right > 0)
            {
                var zero = -left / step;
                var upAtZero = up[index] + (up[index + 1] - up[index]) * zero;
                var downAtZero = down[index] + (down[index + 1] - down[index]) * zero;
                AppendPart(left, 0, down[index] + left, downAtZero);
                AppendPart(0, right, upAtZero, up[index + 1] - right);
            }
            else if (right <= 0)
            {
                AppendPart(left, right, down[index] + left, down[index + 1] + right);
            }
            else
            {
                AppendPart(left, right, up[index] - left, up[index + 1] - right);
            }

            void AppendPart(double from, double to, double clearanceFrom, double clearanceTo)
            {
                clipper.Add(
                    new Point(origin + from, layout.Baseline - from),
                    new Point(origin + to, layout.Baseline - to),
                    clearanceFrom,
                    clearanceTo);
            }
        }
    }
}

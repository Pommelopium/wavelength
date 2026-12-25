using Wavelength.Core.Audio;

namespace Wavelength.Core.Composition;

/// <summary>Verdichtet eine oder mehrere Aufnahmen in zeitlicher Reihenfolge zu einer Amplitudenreihe.</summary>
public static class SeriesSampler
{
    private const double SilentPeak = 1e-4;

    /// <param name="clips">Aufnahmen in der gewünschten Reihenfolge.</param>
    /// <param name="pointCount">Anzahl der darzustellenden Amplituden.</param>
    /// <param name="smoothingPercent">0 = Messwerte unverändert, 100 = stark geglättet.</param>
    /// <param name="matchLoudness">Gleicht unterschiedlich laute Aufnahmen aneinander an.</param>
    public static WaveformSeries Sample(
        IReadOnlyList<WaveformClip> clips,
        int pointCount,
        double smoothingPercent,
        bool matchLoudness)
    {
        ArgumentNullException.ThrowIfNull(clips);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pointCount);

        var ranges = clips.Select(clip => clip.EffectiveRange).ToList();
        var total = ranges.Sum(range => range.Duration) + clips.SkipLast(1).Sum(clip => clip.GapAfterSeconds);
        var upper = new List<double>(pointCount);
        var lower = new List<double>(pointCount);
        var elapsed = 0.0;

        for (var i = 0; i < clips.Count; i++)
        {
            // Grenzen aus der aufsummierten Zeit ableiten, damit sich Rundungsfehler nicht addieren.
            elapsed += ranges[i].Duration;
            var points = Math.Max(1, PointAt(elapsed) - upper.Count);
            AppendClip(clips[i], ranges[i], points);

            if (i < clips.Count - 1)
            {
                elapsed += clips[i].GapAfterSeconds;
                var gapPoints = Math.Max(0, PointAt(elapsed) - upper.Count);
                upper.AddRange(Enumerable.Repeat(0.0, gapPoints));
                lower.AddRange(Enumerable.Repeat(0.0, gapPoints));
            }
        }

        ScaleToUnit(upper, lower);
        return new WaveformSeries(upper, lower);

        int PointAt(double time)
        {
            return total > 0 ? (int)Math.Round(time / total * pointCount) : 0;
        }

        void AppendClip(WaveformClip clip, TimeRange range, int points)
        {
            var (clipUpper, clipLower) = ReadPeaks(clip.Envelope, range, points);
            var originalPeak = PeakOf(clipUpper, clipLower);

            // Jede Aufnahme wird für sich geglättet, damit keine in die nächste hineinläuft.
            clipUpper = Smoother.Smooth(clipUpper, smoothingPercent);
            clipLower = Smoother.Smooth(clipLower, smoothingPercent);

            var smoothedPeak = PeakOf(clipUpper, clipLower);
            var targetPeak = matchLoudness && originalPeak > SilentPeak ? 1 : originalPeak;
            var factor = smoothedPeak > 0 ? targetPeak / smoothedPeak * clip.GainPercent / 100 : 0;
            upper.AddRange(clipUpper.Select(value => value * factor));
            lower.AddRange(clipLower.Select(value => value * factor));
        }
    }

    private static (double[] Upper, double[] Lower) ReadPeaks(PeakEnvelope envelope, TimeRange range, int points)
    {
        var upper = new double[points];
        var lower = new double[points];
        var min = envelope.Min;
        var max = envelope.Max;
        var start = range.Start * envelope.BinsPerSecond;
        var step = range.Duration * envelope.BinsPerSecond / points;

        for (var i = 0; i < points; i++)
        {
            var first = Math.Clamp((int)(start + i * step), 0, envelope.BinCount - 1);
            var end = Math.Clamp((int)(start + (i + 1) * step), first + 1, envelope.BinCount);
            var high = 0f;
            var low = 0f;
            for (var bin = first; bin < end; bin++)
            {
                high = Math.Max(high, max[bin]);
                low = Math.Min(low, min[bin]);
            }

            upper[i] = high;
            lower[i] = -low;
        }

        return (upper, lower);
    }

    private static double PeakOf(double[] upper, double[] lower)
    {
        return Math.Max(upper.Max(), lower.Max());
    }

    private static void ScaleToUnit(List<double> upper, List<double> lower)
    {
        var peak = upper.Concat(lower).DefaultIfEmpty(0).Max();

        // Reine Stille nicht zu einer scheinbaren Wellenform verstärken.
        var factor = peak > SilentPeak ? 1 / peak : 0;
        for (var i = 0; i < upper.Count; i++)
        {
            upper[i] *= factor;
            lower[i] *= factor;
        }
    }
}

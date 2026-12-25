namespace Wavelength.Core.Audio;

public static class SilenceDetector
{
    /// <summary>Vor- und Nachlauf, damit leise Anlaute und Ausklänge erhalten bleiben.</summary>
    private const double PaddingSeconds = 0.03;

    private const float AbsoluteSilence = 1e-4f;

    /// <summary>
    /// Schneidet Stille am Anfang und Ende des Abschnitts ab. Pausen innerhalb bleiben unangetastet.
    /// Die Schwelle gilt relativ zur lautesten Stelle des Abschnitts (z. B. -35 dB).
    /// </summary>
    public static TimeRange Trim(PeakEnvelope envelope, TimeRange range, double thresholdDb)
    {
        ArgumentNullException.ThrowIfNull(envelope);

        var clamped = range.ClampTo(envelope.Duration);
        var (first, end) = envelope.ToBins(clamped);
        var peak = envelope.PeakBetween(first, end);
        if (peak < AbsoluteSilence)
        {
            return clamped;
        }

        var threshold = peak * (float)Math.Pow(10, thresholdDb / 20);
        while (first < end - 1 && envelope.PeakBetween(first, first + 1) < threshold)
        {
            first++;
        }

        while (end > first + 1 && envelope.PeakBetween(end - 1, end) < threshold)
        {
            end--;
        }

        return new TimeRange(
            Math.Max(clamped.Start, first / envelope.BinsPerSecond - PaddingSeconds),
            Math.Min(clamped.End, end / envelope.BinsPerSecond + PaddingSeconds));
    }
}

namespace Wavelength.Core.Audio;

/// <summary>
/// Verdichtete Hüllkurve einer Aufnahme: je Zeitfenster der kleinste und größte gemessene Abtastwert.
/// Ersetzt die Rohdaten für alle weiteren Schritte und bleibt auch bei langen Dateien klein.
/// </summary>
public sealed class PeakEnvelope
{
    private readonly float[] _min;
    private readonly float[] _max;

    internal PeakEnvelope(int sampleRate, int samplesPerBin, long sampleCount, float[] min, float[] max)
    {
        SampleRate = sampleRate;
        SamplesPerBin = samplesPerBin;
        SampleCount = sampleCount;
        _min = min;
        _max = max;
    }

    public int SampleRate { get; }

    public int SamplesPerBin { get; }

    public long SampleCount { get; }

    public int BinCount => _min.Length;

    public double Duration => (double)SampleCount / SampleRate;

    public double BinsPerSecond => (double)SampleRate / SamplesPerBin;

    public ReadOnlySpan<float> Min => _min;

    public ReadOnlySpan<float> Max => _max;

    /// <summary>Größter Betrag im Bereich [firstBin, endBin).</summary>
    public float PeakBetween(int firstBin, int endBin)
    {
        var peak = 0f;
        for (var i = firstBin; i < endBin; i++)
        {
            peak = Math.Max(peak, Math.Max(_max[i], -_min[i]));
        }

        return peak;
    }

    /// <summary>Wandelt einen Zeitabschnitt in einen nicht leeren Bereich von Zeitfenstern um.</summary>
    public (int First, int End) ToBins(TimeRange range)
    {
        var clamped = range.ClampTo(Duration);
        var first = Math.Clamp((int)(clamped.Start * BinsPerSecond), 0, BinCount - 1);
        var end = Math.Clamp((int)Math.Ceiling(clamped.End * BinsPerSecond), first + 1, BinCount);
        return (first, end);
    }
}

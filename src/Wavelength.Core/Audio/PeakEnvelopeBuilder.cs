using System.Numerics;
using System.Runtime.InteropServices;

namespace Wavelength.Core.Audio;

/// <summary>
/// Baut eine <see cref="PeakEnvelope"/> blockweise auf, damit große Dateien nie vollständig
/// im .NET-Speicher liegen müssen. Mehrere Kanäle fließen in dieselbe Hüllkurve ein: So können
/// sich gegenphasige Stereokanäle nicht auslöschen, wie es bei einem Mono-Mix der Fall wäre.
/// </summary>
public sealed class PeakEnvelopeBuilder
{
    public const int MinSamplesPerBin = 16;
    public const int MaxBins = 400_000;

    private readonly int _sampleRate;
    private readonly long _sampleCount;
    private readonly int _samplesPerBin;
    private readonly float[] _min;
    private readonly float[] _max;

    public PeakEnvelopeBuilder(int sampleRate, long sampleCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sampleRate);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sampleCount);

        _sampleRate = sampleRate;
        _sampleCount = sampleCount;
        _samplesPerBin = (int)Math.Max(MinSamplesPerBin, (sampleCount + MaxBins - 1) / MaxBins);

        var bins = (int)((sampleCount + _samplesPerBin - 1) / _samplesPerBin);
        _min = new float[bins];
        _max = new float[bins];
    }

    /// <summary>Verarbeitet einen Block eines Kanals. Reihenfolge und Blockgröße sind beliebig.</summary>
    public void AddBlock(long startSample, ReadOnlySpan<float> samples)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(startSample);
        if (startSample + samples.Length > _sampleCount)
        {
            throw new ArgumentException("Der Block reicht über das Ende der Aufnahme hinaus.", nameof(samples));
        }

        while (!samples.IsEmpty)
        {
            var bin = (int)(startSample / _samplesPerBin);
            var length = (int)Math.Min(samples.Length, _samplesPerBin - startSample % _samplesPerBin);
            var (min, max) = FindMinMax(samples[..length]);

            _min[bin] = Math.Min(_min[bin], min);
            _max[bin] = Math.Max(_max[bin], max);

            samples = samples[length..];
            startSample += length;
        }
    }

    public PeakEnvelope Build()
    {
        return new PeakEnvelope(_sampleRate, _samplesPerBin, _sampleCount, _min, _max);
    }

    private static (float Min, float Max) FindMinMax(ReadOnlySpan<float> samples)
    {
        var min = 0f;
        var max = 0f;
        var vectors = MemoryMarshal.Cast<float, Vector<float>>(samples);

        if (!vectors.IsEmpty)
        {
            var vectorMin = Vector<float>.Zero;
            var vectorMax = Vector<float>.Zero;
            foreach (var vector in vectors)
            {
                vectorMin = Vector.Min(vectorMin, vector);
                vectorMax = Vector.Max(vectorMax, vector);
            }

            for (var i = 0; i < Vector<float>.Count; i++)
            {
                min = Math.Min(min, vectorMin[i]);
                max = Math.Max(max, vectorMax[i]);
            }
        }

        foreach (var sample in samples[(vectors.Length * Vector<float>.Count)..])
        {
            min = Math.Min(min, sample);
            max = Math.Max(max, sample);
        }

        return (min, max);
    }
}

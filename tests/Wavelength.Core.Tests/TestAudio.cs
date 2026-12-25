using Wavelength.Core.Audio;
using Wavelength.Core.Composition;

namespace Wavelength.Core.Tests;

internal static class TestAudio
{
    public const int SampleRate = 8000;

    /// <summary>Sinuston mit zeitabhängiger Lautstärke.</summary>
    public static float[] Tone(double seconds, Func<double, double> volume)
    {
        return Enumerable.Range(0, (int)(seconds * SampleRate))
            .Select(i => (double)i / SampleRate)
            .Select(time => (float)(volume(time) * Math.Sin(2 * Math.PI * 440 * time)))
            .ToArray();
    }

    public static PeakEnvelope Analyze(float[] samples)
    {
        var builder = new PeakEnvelopeBuilder(SampleRate, samples.Length);
        builder.AddBlock(0, samples);
        return builder.Build();
    }

    public static WaveformClip Clip(double seconds, Func<double, double> volume)
    {
        var envelope = Analyze(Tone(seconds, volume));
        return new WaveformClip
        {
            Id = Guid.NewGuid().ToString(),
            Name = "Test",
            Envelope = envelope,
            Selection = new TimeRange(0, envelope.Duration),
            GapAfterSeconds = 0,
        };
    }

    /// <summary>Sprachähnlicher Verlauf: mehrere unterschiedlich laute „Silben“.</summary>
    public static WaveformClip Speech()
    {
        return Clip(2, time => Math.Abs(Math.Sin(time * 7)) * (0.3 + 0.35 * time));
    }
}

using Wavelength.Core.Audio;

namespace Wavelength.Core.Tests;

public class AudioAnalysisTests
{
    [Fact]
    public void Envelope_enthaelt_exakt_die_Extremwerte_jedes_Zeitfensters()
    {
        var random = new Random(42);
        var samples = Enumerable.Range(0, 1003).Select(_ => random.NextSingle() * 2 - 1).ToArray();

        var envelope = TestAudio.Analyze(samples);

        Assert.Equal(63, envelope.BinCount);
        for (var bin = 0; bin < envelope.BinCount; bin++)
        {
            var window = samples.Skip(bin * envelope.SamplesPerBin).Take(envelope.SamplesPerBin).Append(0).ToArray();
            Assert.Equal(window.Min(), envelope.Min[bin]);
            Assert.Equal(window.Max(), envelope.Max[bin]);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(4096)]
    public void Blockgroesse_beeinflusst_das_Ergebnis_nicht(int blockSize)
    {
        var samples = TestAudio.Tone(0.5, time => time);
        var expected = TestAudio.Analyze(samples);
        var builder = new PeakEnvelopeBuilder(TestAudio.SampleRate, samples.Length);

        for (var offset = 0; offset < samples.Length; offset += blockSize)
        {
            builder.AddBlock(offset, samples.AsSpan(offset, Math.Min(blockSize, samples.Length - offset)));
        }

        var actual = builder.Build();
        Assert.Equal(expected.Min.ToArray(), actual.Min.ToArray());
        Assert.Equal(expected.Max.ToArray(), actual.Max.ToArray());
    }

    [Fact]
    public void Gegenphasige_Kanaele_loeschen_sich_nicht_aus()
    {
        var left = TestAudio.Tone(0.2, _ => 0.8);
        var right = left.Select(sample => -sample).ToArray();
        var builder = new PeakEnvelopeBuilder(TestAudio.SampleRate, left.Length);

        builder.AddBlock(0, left);
        builder.AddBlock(0, right);

        var envelope = builder.Build();
        Assert.Equal(0.8f, envelope.PeakBetween(0, envelope.BinCount), 0.01f);
    }

    [Fact]
    public void Lange_Aufnahmen_bleiben_innerhalb_der_Speichergrenze()
    {
        var threeHours = 3L * 3600 * 44100;

        var envelope = new PeakEnvelopeBuilder(44100, threeHours).Build();

        Assert.InRange(envelope.BinCount, 1, PeakEnvelopeBuilder.MaxBins);
        Assert.Equal(3 * 3600, envelope.Duration, 3);
    }

    [Fact]
    public void Block_ueber_das_Ende_hinaus_wird_abgelehnt()
    {
        var builder = new PeakEnvelopeBuilder(8000, 100);

        Assert.Throws<ArgumentException>(() => builder.AddBlock(90, new float[11]));
    }

    [Fact]
    public void Stille_wird_nur_am_Anfang_und_Ende_entfernt()
    {
        // Ton von 0,5 bis 1,0 s und 1,5 bis 2,0 s, dazwischen eine Sprechpause.
        var samples = TestAudio.Tone(3, time => time is (> 0.5 and < 1.0) or (> 1.5 and < 2.0) ? 0.7 : 0.001);
        var envelope = TestAudio.Analyze(samples);

        var trimmed = SilenceDetector.Trim(envelope, new TimeRange(0, 3), -35);

        Assert.Equal(0.47, trimmed.Start, 0.01);
        Assert.Equal(2.03, trimmed.End, 0.01);
    }

    [Fact]
    public void Voellige_Stille_bleibt_ungekuerzt()
    {
        var envelope = TestAudio.Analyze(new float[8000]);

        Assert.Equal(new TimeRange(0.2, 0.8), SilenceDetector.Trim(envelope, new TimeRange(0.2, 0.8), -35));
    }
}

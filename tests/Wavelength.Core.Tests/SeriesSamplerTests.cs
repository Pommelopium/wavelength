using Wavelength.Core.Audio;
using Wavelength.Core.Composition;

namespace Wavelength.Core.Tests;

public class SeriesSamplerTests
{
    [Fact]
    public void Amplituden_folgen_dem_Lautstaerkeverlauf_der_Aufnahme()
    {
        var clip = TestAudio.Clip(2, time => time / 2);

        var series = SeriesSampler.Sample([clip], 20, 0, false);

        Assert.Equal(20, series.Count);
        for (var i = 0; i < series.Count; i++)
        {
            Assert.Equal((i + 1) / 20.0, series.Peak(i), 0.02);
        }
    }

    [Fact]
    public void Nur_der_gewaehlte_Abschnitt_wird_dargestellt()
    {
        var clip = TestAudio.Clip(2, time => time < 1 ? 0.9 : 0.1) with { Selection = new TimeRange(0.9, 1.1) };

        var series = SeriesSampler.Sample([clip], 10, 0, false);

        Assert.All(Enumerable.Range(0, 5), i => Assert.InRange(series.Peak(i), 0.9, 1));
        Assert.All(Enumerable.Range(5, 5), i => Assert.InRange(series.Peak(i), 0.05, 0.15));
    }

    [Fact]
    public void Glaettung_erhaelt_Spitzenwert_und_zeitliche_Lage()
    {
        var clip = TestAudio.Clip(2, time => Math.Exp(-Math.Pow((time - 0.6) / 0.15, 2)));

        var series = SeriesSampler.Sample([clip], 200, 60, false);

        var values = Enumerable.Range(0, series.Count).Select(series.Peak).ToList();
        Assert.Equal(1, values.Max(), 6);
        Assert.InRange(values.IndexOf(values.Max()), 57, 63);
    }

    [Fact]
    public void Aufnahmen_erscheinen_in_Reihenfolge_mit_Pause_und_anteiliger_Laenge()
    {
        var quiet = TestAudio.Clip(1, _ => 0.4) with { GapAfterSeconds = 1 };
        var loud = TestAudio.Clip(2, _ => 0.8);

        var series = SeriesSampler.Sample([quiet, loud], 40, 0, false);

        Assert.Equal(40, series.Count);
        Assert.All(Enumerable.Range(0, 10), i => Assert.Equal(0.5, series.Peak(i), 0.02));
        Assert.All(Enumerable.Range(10, 10), i => Assert.Equal(0, series.Peak(i)));
        Assert.All(Enumerable.Range(20, 20), i => Assert.Equal(1, series.Peak(i), 0.02));
    }

    [Fact]
    public void Lautstaerkeangleichung_hebt_leise_Aufnahmen_an()
    {
        var quiet = TestAudio.Clip(1, _ => 0.1);
        var loud = TestAudio.Clip(1, _ => 0.9);

        var series = SeriesSampler.Sample([quiet, loud], 20, 0, true);

        Assert.All(Enumerable.Range(0, 20), i => Assert.InRange(series.Peak(i), 0.95, 1));
    }

    [Fact]
    public void Verstaerkung_wirkt_nur_auf_die_jeweilige_Aufnahme()
    {
        var first = TestAudio.Clip(1, _ => 0.5) with { GainPercent = 50 };
        var second = TestAudio.Clip(1, _ => 0.5);

        var series = SeriesSampler.Sample([first, second], 20, 0, false);

        Assert.Equal(0.5, series.Peak(5), 0.02);
        Assert.Equal(1, series.Peak(15), 0.02);
    }

    [Fact]
    public void Stille_erzeugt_keine_erfundene_Wellenform()
    {
        var series = SeriesSampler.Sample([TestAudio.Clip(1, _ => 0)], 50, 30, true);

        Assert.All(Enumerable.Range(0, 50), i => Assert.Equal(0, series.Peak(i)));
    }
}

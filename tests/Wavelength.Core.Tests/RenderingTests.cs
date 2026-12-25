using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Wavelength.Core.Composition;
using Wavelength.Core.Design;
using Wavelength.Core.Rendering;

namespace Wavelength.Core.Tests;

public partial class RenderingTests
{
    public static TheoryData<WaveformStyle> Styles => new(Enum.GetValues<WaveformStyle>());

    [Theory]
    [MemberData(nameof(Styles))]
    public void Zeichnung_bleibt_innerhalb_des_Bildrands(WaveformStyle style)
    {
        foreach (var symmetry in Enum.GetValues<SymmetryMode>())
        {
            var settings = StylePresets.For(style) with
            {
                AmplitudePercent = 100, MarginPercent = 8, ShowBaseline = true, Symmetry = symmetry,
            };
            var scene = WaveformDesigner.Render([TestAudio.Speech()], settings).Scene;

            foreach (var path in scene.Paths)
            {
                var overhang = path.StrokeWidth / 2;
                foreach (var point in Points(path))
                {
                    // Gerade Balkenenden ragen nur seitlich über, Punkte sind auf 0,01 gerundet.
                    Assert.InRange(point.X, 80 + overhang - 0.02, 920 - overhang + 0.02);
                    Assert.InRange(point.Y, 80 + overhang - 0.02, scene.Height - 80 - overhang + 0.02);
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Styles))]
    public void Unterschiedliche_Aufnahmen_ergeben_unterschiedliche_Zeichnungen(WaveformStyle style)
    {
        var settings = StylePresets.For(style);

        var rising = SvgFor(TestAudio.Clip(1, time => time), settings);
        var falling = SvgFor(TestAudio.Clip(1, time => 1 - time), settings);

        Assert.NotEqual(rising, falling);
        Assert.Equal(rising, SvgFor(TestAudio.Clip(1, time => time), settings));
    }

    [Theory]
    [MemberData(nameof(Styles))]
    public void Stille_und_Extremwerte_fuehren_zu_gueltigen_Pfaden(WaveformStyle style)
    {
        var settings = StylePresets.For(style) with { AspectRatio = 12, MarginPercent = 25, Detail = 1 };

        var svg = SvgFor(TestAudio.Clip(0.5, _ => 0), settings);

        Assert.DoesNotContain("NaN", svg);
        Assert.DoesNotContain("∞", svg);
        XDocument.Parse(svg);
    }

    [Fact]
    public void Balkenabstand_und_Balkenbreite_entsprechen_den_Einstellungen()
    {
        var settings = StylePresets.For(WaveformStyle.Bars) with { BarWidth = 10, BarGap = 15 };

        var result = WaveformDesigner.Render([TestAudio.Speech()], settings);

        var path = Assert.Single(result.Scene.Paths);
        var xs = Points(path).Select(point => point.X).Distinct().ToList();
        Assert.Equal(10, path.StrokeWidth);
        Assert.Equal(result.PointCount, xs.Count);
        Assert.All(xs.Zip(xs.Skip(1)), pair => Assert.Equal(25, pair.Second - pair.First, 0.02));
        Assert.Equal(1000, xs[0] + xs[^1], 0.02);
    }

    [Fact]
    public void SingleSided_zeichnet_nichts_unterhalb_der_Grundlinie()
    {
        var settings = StylePresets.For(WaveformStyle.SingleSided);

        var scene = WaveformDesigner.Render([TestAudio.Speech()], settings).Scene;

        var baseline = Points(scene.Paths[1]).First().Y;
        Assert.All(Points(scene.Paths[0]), point => Assert.True(point.Y <= baseline));
    }

    [Theory]
    [InlineData(RadialDirection.Outward)]
    [InlineData(RadialDirection.Inward)]
    [InlineData(RadialDirection.Both)]
    public void Radial_richtet_Ausschlaege_am_Grundkreis_aus(RadialDirection direction)
    {
        var settings = StylePresets.For(WaveformStyle.Radial) with
        {
            RadialDirection = direction, RadialGapDegrees = 60, InnerRadiusPercent = 50, MarginPercent = 0, LineWidth = 2,
        };

        var points = Points(WaveformDesigner.Render([TestAudio.Speech()], settings).Scene.Paths[0]).ToList();

        var radii = points.Select(point => Math.Sqrt(Math.Pow(point.X - 500, 2) + Math.Pow(point.Y - 500, 2))).ToList();
        const double baseRadius = 249.5;
        Assert.Equal(direction != RadialDirection.Inward, radii.Max() > baseRadius + 5);
        Assert.Equal(direction != RadialDirection.Outward, radii.Min() < baseRadius - 5);

        // Öffnung von 60 Grad, zentriert bei 12 Uhr.
        var firstAngle = Math.Atan2(points[0].X - 500, 500 - points[0].Y) * 180 / Math.PI;
        Assert.Equal(30, firstAngle, 0.1);
    }

    [Fact]
    public void Spiegelung_kehrt_die_Koordinaten_um()
    {
        var settings = StylePresets.For(WaveformStyle.Classic) with { Symmetry = SymmetryMode.UpperOnly };
        var clip = TestAudio.Speech();
        var original = Points(WaveformDesigner.Render([clip], settings).Scene.Paths[0]);
        var flippedSettings = settings with { FlipHorizontal = true, FlipVertical = true };

        var flipped = Points(WaveformDesigner.Render([clip], flippedSettings).Scene.Paths[0]);

        Assert.All(original.Zip(flipped), pair =>
        {
            Assert.Equal(1000, pair.First.X + pair.Second.X, 0.02);
            Assert.Equal(settings.CanvasHeight, pair.First.Y + pair.Second.Y, 0.02);
        });
    }

    [Theory]
    [MemberData(nameof(Styles))]
    public void Tattoo_Modus_haelt_Mindestmasse_ein(WaveformStyle style)
    {
        var settings = StylePresets.For(style) with
        {
            Color = "#ff0000",
            Background = BackgroundMode.White,
            LineWidth = 0.5,
            BarWidth = 1,
            BarGap = 1,
            Detail = 800,
            RadialDirection = RadialDirection.Both,
            Tattoo = new TattooSettings { Enabled = true, WidthMm = 60, MinLineMm = 0.4, MinGapMm = 0.8 },
        };

        var result = WaveformDesigner.Render([TestAudio.Speech()], settings);

        Assert.Equal("#000000", result.Scene.Color);
        Assert.Null(result.Scene.Background);
        Assert.All(result.Scene.Paths, path => Assert.True(path.StrokeWidth / settings.Tattoo.UnitsPerMm >= 0.4 - 1e-9));

        var frame = Frame.For(result.Settings);
        var layout = RadialLayout.For(result.Settings, frame);
        var length = style == WaveformStyle.Radial ? layout.InnermostRadius * layout.SweepRadians : frame.Width;
        var pitchMm = length / result.PointCount / settings.Tattoo.UnitsPerMm;
        Assert.True(pitchMm >= 1.2 - 0.01, $"Abstand der Amplituden beträgt nur {pitchMm} mm.");
    }

    [Fact]
    public void Tattoo_Vereinfachung_erhaelt_die_Struktur_der_Aufnahme()
    {
        var clip = TestAudio.Clip(2, time => time is > 1.2 and < 1.4 ? 0.9 : 0.2);
        var settings = StylePresets.For(WaveformStyle.Bars) with
        {
            Tattoo = new TattooSettings { Enabled = true, SimplifyPercent = 100 },
        };

        var result = WaveformDesigner.Render([clip], settings);

        var plain = WaveformDesigner.Render([clip], settings with { Tattoo = new TattooSettings { Enabled = true } });
        var lengths = Points(result.Scene.Paths[0]).Chunk(2).Select(bar => bar[1].Y - bar[0].Y).ToList();
        var tallest = (double)lengths.IndexOf(lengths.Max()) / lengths.Count;
        Assert.True(result.PointCount < plain.PointCount / 2);
        Assert.InRange(tallest, 0.55, 0.7);
    }

    [Fact]
    public void Svg_enthaelt_reale_Masse_und_Hintergrund()
    {
        var settings = new DesignSettings { AspectRatio = 4, Background = BackgroundMode.Black };
        var scene = WaveformDesigner.Render([TestAudio.Speech()], settings).Scene;

        var root = XDocument.Parse(SvgWriter.Write(scene, 120)).Root;

        Assert.NotNull(root);
        Assert.Equal("120mm", root.Attribute("width")?.Value);
        Assert.Equal("30mm", root.Attribute("height")?.Value);
        Assert.Equal("0 0 1000 250", root.Attribute("viewBox")?.Value);
        Assert.Equal("#000000", root.Elements().First().Attribute("fill")?.Value);
    }

    [Fact]
    public void Ausgabe_ist_unabhaengig_von_der_Systemsprache()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            Assert.DoesNotContain(",", SvgFor(TestAudio.Speech(), new DesignSettings()));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Stilwechsel_behaelt_stilunabhaengige_Einstellungen()
    {
        var current = new DesignSettings { Color = "#123456", MarginPercent = 12, FlipVertical = true };

        var switched = StylePresets.SwitchTo(current, StylePresets.For(WaveformStyle.Radial));

        Assert.Equal(WaveformStyle.Radial, switched.Style);
        Assert.Equal("#123456", switched.Color);
        Assert.Equal(12, switched.MarginPercent);
        Assert.True(switched.FlipVertical);
        Assert.Equal(1, switched.AspectRatio);
    }

    private static string SvgFor(WaveformClip clip, DesignSettings settings)
    {
        return SvgWriter.Write(WaveformDesigner.Render([clip], settings).Scene);
    }

    private static IEnumerable<Point> Points(ScenePath path)
    {
        return Number().Matches(path.Data)
            .Select(match => double.Parse(match.Value, CultureInfo.InvariantCulture))
            .Chunk(2)
            .Select(pair => new Point(pair[0], pair[1]));
    }

    [GeneratedRegex(@"-?\d+(\.\d+)?")]
    private static partial Regex Number();
}

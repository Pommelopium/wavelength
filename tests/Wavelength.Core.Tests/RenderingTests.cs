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

        // Bei Kreisen und Formen misst der folgende Test die tatsächlichen Abstände.
        if (style is WaveformStyle.Radial or WaveformStyle.Spiral or WaveformStyle.Sunburst or WaveformStyle.Shape)
        {
            return;
        }

        var perLine = style == WaveformStyle.Mountains ? result.Settings.Detail : result.PointCount;
        var pitchMm = Frame.For(result.Settings).Width / perLine / settings.Tattoo.UnitsPerMm;
        Assert.True(pitchMm >= 1.2 - 0.01, $"Abstand der Amplituden beträgt nur {pitchMm} mm.");
    }

    [Theory]
    [InlineData(WaveformStyle.Radial, ShapeKind.Heart)]
    [InlineData(WaveformStyle.Spiral, ShapeKind.Heart)]
    [InlineData(WaveformStyle.Sunburst, ShapeKind.Heart)]
    [InlineData(WaveformStyle.Shape, ShapeKind.Heart)]
    [InlineData(WaveformStyle.Shape, ShapeKind.Infinity)]
    [InlineData(WaveformStyle.Shape, ShapeKind.Custom)]
    public void Tattoo_Modus_haelt_Abstand_zwischen_allen_Strichen(WaveformStyle style, ShapeKind shape)
    {
        var settings = StylePresets.For(style) with
        {
            Shape = shape,
            CustomShape = [new(0, 0), new(60, 5), new(80, 40), new(40, 70), new(5, 40), new(50, 30), new(140, 60)],
            Detail = 800,
            LineCount = 10,
            AmplitudePercent = 100,
            ShowBaseline = false,
            Tattoo = new TattooSettings { Enabled = true, WidthMm = 90, MinLineMm = 0.4, MinGapMm = 0.8 },
        };

        var scene = WaveformDesigner.Render([TestAudio.Clip(2, _ => 0.9)], settings).Scene;

        var path = Assert.Single(scene.Paths);
        var strokes = Points(path).Chunk(style == WaveformStyle.Sunburst ? 3 : 2).ToList();
        var closest = double.PositiveInfinity;
        for (var i = 0; i < strokes.Count; i++)
        {
            for (var j = i + 1; j < strokes.Count; j++)
            {
                closest = Math.Min(closest, DistanceBetween(strokes[i], strokes[j]));
            }
        }

        var gapMm = (closest - path.StrokeWidth) / settings.Tattoo.UnitsPerMm;
        Assert.True(strokes.Count > 20, $"Nur {strokes.Count} Striche.");
        Assert.True(gapMm >= 0.8 * 0.97, $"Freiraum beträgt nur {gapMm} mm.");
    }

    [Theory]
    [InlineData(ShapeKind.Heart)]
    [InlineData(ShapeKind.Infinity)]
    [InlineData(ShapeKind.Custom)]
    public void Striche_einer_Form_kreuzen_sich_nicht(ShapeKind shape)
    {
        var settings = StylePresets.For(WaveformStyle.Shape) with
        {
            Shape = shape, Detail = 300, LineWidth = 1, AmplitudePercent = 100, ShowBaseline = false,
        };

        var scene = WaveformDesigner.Render([TestAudio.Clip(2, _ => 0.9)], settings).Scene;

        var strokes = Points(scene.Paths[0]).Chunk(2).ToList();
        for (var i = 0; i < strokes.Count; i++)
        {
            for (var j = i + 1; j < strokes.Count; j++)
            {
                Assert.True(DistanceBetween(strokes[i], strokes[j]) > 0, $"Striche {i} und {j} kreuzen sich.");
            }
        }
    }

    [Fact]
    public void Dots_zeigt_laute_Stellen_mit_groesseren_Punkten()
    {
        var settings = StylePresets.For(WaveformStyle.Dots);

        var scene = WaveformDesigner.Render([TestAudio.Clip(1, time => time)], settings).Scene;

        var widths = Points(scene.Paths[0]).Chunk(13).Select(dot => (X: dot[6].X, Width: dot[0].X - dot[6].X)).ToList();
        Assert.True(widths.Where(dot => dot.X > 800).Max(dot => dot.Width) > 2 * widths.Where(dot => dot.X < 150).Max(dot => dot.Width));
    }

    [Fact]
    public void StackedDots_stapelt_mehr_Punkte_an_lauten_Stellen()
    {
        var settings = StylePresets.For(WaveformStyle.StackedDots);

        var scene = WaveformDesigner.Render([TestAudio.Clip(1, time => time)], settings).Scene;

        var stacks = Points(scene.Paths[0]).GroupBy(point => point.X).OrderBy(group => group.Key).Select(group => group.Count() / 2).ToList();
        Assert.Equal(1, stacks[0]);
        Assert.True(stacks[^1] > 10);
    }

    [Fact]
    public void Echolinien_kreuzen_sich_nicht_und_flachen_nach_aussen_ab()
    {
        var settings = StylePresets.For(WaveformStyle.Echo) with { Symmetry = SymmetryMode.UpperOnly, LineCount = 4 };

        var result = WaveformDesigner.Render([TestAudio.Speech()], settings);

        // Je Linie Anfangspunkt plus drei Punkte je Kurvenstück; jeder dritte liegt auf der Linie.
        var perLine = 1 + 3 * (result.PointCount + 1);
        var lines = Points(result.Scene.Paths[1]).Chunk(perLine).Select(line => line.Where((_, i) => i % 3 == 0).ToList()).ToList();
        Assert.Equal(4, lines.Count);
        foreach (var (inner, outer) in lines.Zip(lines.Skip(1)))
        {
            Assert.All(inner.Zip(outer), pair => Assert.True(pair.First.Y - pair.Second.Y > settings.LineWidth));
            Assert.True(Span(outer) < Span(inner));
        }

        static double Span(List<Point> line)
        {
            return line.Max(point => point.Y) - line.Min(point => point.Y);
        }
    }

    [Fact]
    public void Schraffur_bleibt_innerhalb_des_Umrisses()
    {
        var settings = StylePresets.For(WaveformStyle.Hatching) with { Symmetry = SymmetryMode.Natural };

        var scene = WaveformDesigner.Render([TestAudio.Speech()], settings).Scene;

        var contour = Points(scene.Paths[0]).ToList();
        var half = contour.Count / 2;
        var upper = contour.Take(half + 1).ToList();
        var lower = contour.Skip(half).Reverse().ToList();
        Assert.All(Points(scene.Paths[1]), point =>
        {
            // An steilen Flanken wirkt sich die Rundung von X auf 0,01 stark auf die Höhe aus.
            Assert.True(point.Y >= Math.Min(HeightAt(upper, point.X - 0.02), HeightAt(upper, point.X + 0.02)) - 0.02);
            Assert.True(point.Y <= Math.Max(HeightAt(lower, point.X - 0.02), HeightAt(lower, point.X + 0.02)) + 0.02);
        });

        static double HeightAt(List<Point> line, double x)
        {
            var right = Math.Clamp(line.FindIndex(point => point.X >= x), 1, line.Count - 1);
            var (from, to) = (line[right - 1], line[right]);
            return from.Y + (to.Y - from.Y) * (x - from.X) / (to.X - from.X);
        }
    }

    [Fact]
    public void Bergketten_verdecken_die_dahinter_liegenden()
    {
        var settings = StylePresets.For(WaveformStyle.Mountains);

        var quiet = WaveformDesigner.Render([TestAudio.Clip(2, _ => 0)], settings).Scene;
        var loud = WaveformDesigner.Render([TestAudio.Speech()], settings).Scene;

        // Ohne Ausschlag ist jede Kette vollständig sichtbar, sonst entstehen durch Verdeckung Teilstücke.
        Assert.Equal(20, quiet.Paths[0].Data.Count(character => character == 'M'));
        Assert.True(loud.Paths[0].Data.Count(character => character == 'M') > 20);
    }

    [Fact]
    public void Versehentlich_leere_Zeichnung_faellt_auf_die_Standardlinie_zurueck()
    {
        var settings = StylePresets.For(WaveformStyle.Shape) with { Shape = ShapeKind.Custom };

        var empty = SvgFor(TestAudio.Speech(), settings);

        Assert.DoesNotContain("NaN", empty);
        Assert.Equal(empty, SvgFor(TestAudio.Speech(), settings with { CustomShape = [new(5, 5), new(5, 5)] }));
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

    /// <summary>Kleinster Abstand zweier Linienzüge, 0 bei Überschneidung.</summary>
    private static double DistanceBetween(Point[] first, Point[] second)
    {
        var closest = double.PositiveInfinity;
        for (var i = 1; i < first.Length; i++)
        {
            for (var j = 1; j < second.Length; j++)
            {
                var (a, b, c, d) = (first[i - 1], first[i], second[j - 1], second[j]);
                if (Side(a, b, c) * Side(a, b, d) < 0 && Side(c, d, a) * Side(c, d, b) < 0)
                {
                    return 0;
                }

                closest = new[] { closest, ToSegment(a, c, d), ToSegment(b, c, d), ToSegment(c, a, b), ToSegment(d, a, b) }.Min();
            }
        }

        return closest;

        static double Side(Point from, Point to, Point point)
        {
            return (to.X - from.X) * (point.Y - from.Y) - (to.Y - from.Y) * (point.X - from.X);
        }

        static double ToSegment(Point point, Point from, Point to)
        {
            var (x, y) = (to.X - from.X, to.Y - from.Y);
            var squared = x * x + y * y;
            var along = squared > 0 ? Math.Clamp(((point.X - from.X) * x + (point.Y - from.Y) * y) / squared, 0, 1) : 0;
            return Math.Sqrt(Math.Pow(from.X + along * x - point.X, 2) + Math.Pow(from.Y + along * y - point.Y, 2));
        }
    }

    [GeneratedRegex(@"-?\d+(\.\d+)?")]
    private static partial Regex Number();
}

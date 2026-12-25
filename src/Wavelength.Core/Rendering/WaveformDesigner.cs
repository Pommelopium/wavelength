using Wavelength.Core.Composition;
using Wavelength.Core.Design;

namespace Wavelength.Core.Rendering;

/// <param name="Scene">Fertige Zeichnung.</param>
/// <param name="Settings">Tatsächlich verwendete Einstellungen, im Tattoo-Modus also die angepassten.</param>
/// <param name="PointCount">Anzahl der dargestellten Amplituden.</param>
public sealed record DesignResult(WaveformScene Scene, DesignSettings Settings, int PointCount);

/// <summary>Einstiegspunkt: Aufnahmen und Einstellungen hinein, fertige Zeichnung heraus.</summary>
public static class WaveformDesigner
{
    private static readonly Dictionary<WaveformStyle, IWaveformRenderer> Renderers = new()
    {
        [WaveformStyle.Classic] = new ContourRenderer(curved: false, singleSided: false),
        [WaveformStyle.Minimalist] = new MinimalistRenderer(),
        [WaveformStyle.Bars] = new BarsRenderer(),
        [WaveformStyle.Organic] = new ContourRenderer(curved: true, singleSided: false),
        [WaveformStyle.SingleSided] = new ContourRenderer(curved: true, singleSided: true),
        [WaveformStyle.Radial] = new RadialRenderer(),
        [WaveformStyle.Dots] = new DotsRenderer(),
        [WaveformStyle.StackedDots] = new StackedDotsRenderer(),
        [WaveformStyle.Echo] = new EchoRenderer(),
        [WaveformStyle.Skyline] = new SkylineRenderer(),
        [WaveformStyle.Ribbon] = new RibbonRenderer(),
        [WaveformStyle.Hatching] = new HatchingRenderer(),
        [WaveformStyle.Spiral] = new SpiralRenderer(),
        [WaveformStyle.Sunburst] = new SunburstRenderer(),
        [WaveformStyle.Shape] = new ShapeRenderer(),
        [WaveformStyle.Heartbeat] = new HeartbeatRenderer(),
        [WaveformStyle.Mountains] = new MountainsRenderer(),
    };

    public static DesignResult Render(
        IReadOnlyList<WaveformClip> clips,
        DesignSettings settings,
        bool matchLoudness = false)
    {
        ArgumentNullException.ThrowIfNull(clips);
        ArgumentNullException.ThrowIfNull(settings);
        if (clips.Count == 0)
        {
            throw new ArgumentException("Mindestens eine Aufnahme wird benötigt.", nameof(clips));
        }

        var effective = TattooOptimizer.Apply(settings);
        var renderer = RendererFor(effective.Style);
        var frame = Frame.For(effective);
        var pointCount = renderer.GetPointCount(effective, frame);
        var series = SeriesSampler.Sample(clips, pointCount, effective.SmoothingPercent, matchLoudness);
        var scene = new WaveformScene(
            DesignSettings.CanvasWidth,
            effective.CanvasHeight,
            effective.Color,
            effective.BackgroundColor,
            renderer.Render(series, effective, frame));

        return new DesignResult(scene, effective, series.Count);
    }

    internal static IWaveformRenderer RendererFor(WaveformStyle style)
    {
        return Renderers[style];
    }
}

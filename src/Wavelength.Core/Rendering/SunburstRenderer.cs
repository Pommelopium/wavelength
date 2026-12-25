using Wavelength.Core.Composition;
using Wavelength.Core.Design;

namespace Wavelength.Core.Rendering;

/// <summary>Spitz zulaufende Sonnenstrahlen um eine freie Mitte, etwa für Datum oder Initialen.</summary>
public sealed class SunburstRenderer : IWaveformRenderer
{
    /// <summary>Freiraum zwischen zwei Strahlen am Grundkreis, als Anteil am Strahlenabstand.</summary>
    private const double GapFraction = 0.2;

    public int GetPointCount(DesignSettings settings, Frame frame)
    {
        return settings.Detail;
    }

    public double GetAvailableLength(DesignSettings settings, Frame frame)
    {
        var layout = LayoutFor(settings, frame);
        return layout.BaseRadius * layout.SweepRadians;
    }

    public IReadOnlyList<ScenePath> Render(WaveformSeries series, DesignSettings settings, Frame frame)
    {
        var layout = LayoutFor(settings, frame);
        var pitch = layout.BaseRadius * layout.SweepRadians / series.Count;
        var gap = Math.Max(settings.MinGap, pitch * GapFraction);

        // Ein einzelner Strahl darf nicht den ganzen Kreis umspannen.
        var halfAngle = Math.Clamp((pitch - gap - settings.LineWidth) / 2 / layout.BaseRadius, 0.0005, Math.PI / 8);
        var path = new PathBuilder(settings);

        for (var i = 0; i < series.Count; i++)
        {
            var angle = layout.AngleAt(i, series.Count);
            var left = layout.PointAt(angle - halfAngle, layout.BaseRadius);
            var right = layout.PointAt(angle + halfAngle, layout.BaseRadius);
            var tip = layout.PointAt(angle, layout.BaseRadius + series.Peak(i) * layout.OutwardLength);
            path.MoveTo(left.X, left.Y).LineTo(tip.X, tip.Y).LineTo(right.X, right.Y).Close();
        }

        var rays = new ScenePath(path.ToString(), settings.Filled, settings.LineWidth, settings.RoundCaps);
        return settings.ShowBaseline ? [rays, Baseline.Circular(settings, layout)] : [rays];
    }

    private static RadialLayout LayoutFor(DesignSettings settings, Frame frame)
    {
        return RadialLayout.For(settings with { RadialDirection = RadialDirection.Outward }, frame);
    }
}

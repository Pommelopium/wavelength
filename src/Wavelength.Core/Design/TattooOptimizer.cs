using Wavelength.Core.Rendering;

namespace Wavelength.Core.Design;

/// <summary>
/// Leitet aus einer Gestaltung eine stechbare Fassung ab. Verändert werden nur Farbe, Strichstärken
/// und die Anzahl der Amplituden; die Amplituden selbst stammen weiterhin aus der Aufnahme.
/// </summary>
public static class TattooOptimizer
{
    public const int MinDetail = 8;

    public static DesignSettings Apply(DesignSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var tattoo = settings.Tattoo;
        if (!tattoo.Enabled)
        {
            return settings;
        }

        var minLine = tattoo.MinLineMm * tattoo.UnitsPerMm;
        var minGap = tattoo.MinGapMm * tattoo.UnitsPerMm;
        var keep = 1 - 0.7 * Math.Clamp(tattoo.SimplifyPercent, 0, 100) / 100;

        // Weniger Balken entstehen, indem Balken und Abstand gemeinsam wachsen.
        var optimized = settings with
        {
            Color = "#000000",
            Background = BackgroundMode.Transparent,
            LineWidth = Math.Max(settings.LineWidth, minLine),
            BarWidth = Math.Max(settings.BarWidth / keep, minLine),
            BarGap = Math.Max(settings.BarGap / keep, minGap),
        };

        var maxDetail = AvailableLength(optimized) / (optimized.LineWidth + minGap) - 1;
        var detail = Math.Min(settings.Detail * keep, maxDetail);
        return optimized with { Detail = Math.Max(MinDetail, (int)detail) };
    }

    /// <summary>Strecke, auf der sich die Amplituden an der engsten Stelle verteilen.</summary>
    private static double AvailableLength(DesignSettings settings)
    {
        var frame = Frame.For(settings);
        if (settings.Style != WaveformStyle.Radial)
        {
            return frame.Inset(settings.LineWidth / 2).Width;
        }

        var layout = RadialLayout.For(settings, frame);
        return layout.InnermostRadius * layout.SweepRadians;
    }
}

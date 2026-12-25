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
        var minGap = settings.MinGap;
        var keep = 1 - 0.7 * Math.Clamp(tattoo.SimplifyPercent, 0, 100) / 100;

        // Weniger Balken entstehen, indem Balken und Abstand gemeinsam wachsen.
        var optimized = settings with
        {
            Color = "#000000",
            Background = BackgroundMode.Transparent,
            LineWidth = Math.Max(settings.LineWidth, minLine),
            BarWidth = Math.Max(settings.BarWidth / keep, minLine),
            BarGap = Math.Max(settings.BarGap / keep, minGap),
            LineCount = Math.Max(1, (int)Math.Round(settings.LineCount * keep)),
        };

        var available = WaveformDesigner.RendererFor(settings.Style).GetAvailableLength(optimized, Frame.For(optimized));
        var maxDetail = available / (optimized.LineWidth + minGap) - 1;
        var detail = Math.Min(settings.Detail * keep, maxDetail);
        return optimized with { Detail = Math.Max(MinDetail, (int)detail) };
    }
}

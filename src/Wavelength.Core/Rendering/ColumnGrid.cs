using Wavelength.Core.Design;

namespace Wavelength.Core.Rendering;

/// <summary>Spalten aus Elementen fester Breite; ihre Anzahl ergibt sich aus Breite und Abstand.</summary>
internal static class ColumnGrid
{
    public static double Pitch(DesignSettings settings)
    {
        return settings.BarWidth + settings.BarGap;
    }

    public static int Count(DesignSettings settings, Frame frame)
    {
        return Math.Max(1, (int)((frame.Width + settings.BarGap) / Pitch(settings) + 1e-9));
    }

    /// <summary>Mitte der ersten Spalte. Nicht teilbare Restbreite wird auf beide Seiten verteilt.</summary>
    public static double FirstCenter(DesignSettings settings, Frame frame, int count)
    {
        var used = count * Pitch(settings) - settings.BarGap;
        return frame.X + (frame.Width - used) / 2 + settings.BarWidth / 2;
    }
}

using Wavelength.Core.Composition;
using Wavelength.Core.Design;

namespace Wavelength.Core.Rendering;

/// <summary>Ein Darstellungsstil. Neue Stile werden in <see cref="WaveformDesigner"/> registriert.</summary>
public interface IWaveformRenderer
{
    /// <summary>Anzahl der Amplituden, die der Stil bei diesen Einstellungen darstellt.</summary>
    int GetPointCount(DesignSettings settings, Frame frame);

    /// <summary>
    /// Strecke, auf der sich <see cref="DesignSettings.Detail"/> Amplituden an der engsten Stelle verteilen.
    /// Der Tattoo-Modus leitet daraus ab, wie viele Amplituden mit Mindestabstand Platz haben.
    /// </summary>
    double GetAvailableLength(DesignSettings settings, Frame frame)
    {
        return frame.Inset(settings.LineWidth / 2).Width;
    }

    IReadOnlyList<ScenePath> Render(WaveformSeries series, DesignSettings settings, Frame frame);
}

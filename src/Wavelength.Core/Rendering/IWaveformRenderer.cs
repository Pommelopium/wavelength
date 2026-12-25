using Wavelength.Core.Composition;
using Wavelength.Core.Design;

namespace Wavelength.Core.Rendering;

/// <summary>Ein Darstellungsstil. Neue Stile werden in <see cref="WaveformDesigner"/> registriert.</summary>
public interface IWaveformRenderer
{
    /// <summary>Anzahl der Amplituden, die der Stil bei diesen Einstellungen darstellt.</summary>
    int GetPointCount(DesignSettings settings, Frame frame);

    IReadOnlyList<ScenePath> Render(WaveformSeries series, DesignSettings settings, Frame frame);
}

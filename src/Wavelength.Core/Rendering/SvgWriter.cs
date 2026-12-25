using System.Globalization;
using System.Security;
using System.Text;

namespace Wavelength.Core.Rendering;

public static class SvgWriter
{
    /// <param name="scene">Zu schreibende Zeichnung.</param>
    /// <param name="widthMm">Reale Breite; ohne Angabe wird die Breite in Pixeln angegeben.</param>
    public static string Write(WaveformScene scene, double? widthMm = null)
    {
        ArgumentNullException.ThrowIfNull(scene);

        var unit = widthMm is null ? "px" : "mm";
        var width = widthMm ?? scene.Width;
        var height = width * scene.Height / scene.Width;
        var color = SecurityElement.Escape(scene.Color);
        var svg = new StringBuilder();

        svg.Append(CultureInfo.InvariantCulture, $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{width:0.##}{unit}\" height=\"{height:0.##}{unit}\" viewBox=\"0 0 {scene.Width:0.##} {scene.Height:0.##}\">\n");
        if (scene.Background is not null)
        {
            svg.Append(CultureInfo.InvariantCulture, $"  <rect width=\"100%\" height=\"100%\" fill=\"{SecurityElement.Escape(scene.Background)}\"/>\n");
        }

        foreach (var path in scene.Paths)
        {
            var fill = path.Filled ? color : "none";
            svg.Append(CultureInfo.InvariantCulture, $"  <path fill=\"{fill}\" stroke=\"{color}\" stroke-width=\"{path.StrokeWidth:0.###}\" stroke-linejoin=\"round\" stroke-linecap=\"{(path.RoundCaps ? "round" : "butt")}\" d=\"{path.Data}\"/>\n");
        }

        return svg.Append("</svg>\n").ToString();
    }
}

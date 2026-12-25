using System.Globalization;
using Wavelength.Core.Design;

namespace Wavelength.Web.State;

/// <summary>Deutsche Bezeichnungen und Zahlenformate der Oberfläche.</summary>
internal static class Texts
{
    public static string Name(WaveformStyle style)
    {
        return style switch
        {
            WaveformStyle.Classic => "Classic",
            WaveformStyle.Minimalist => "Minimalist",
            WaveformStyle.Bars => "Audio Bars",
            WaveformStyle.Organic => "Organic",
            WaveformStyle.SingleSided => "Single-Sided",
            WaveformStyle.Radial => "Radial",
            WaveformStyle.Dots => "Dots",
            WaveformStyle.StackedDots => "Stacked Dots",
            WaveformStyle.Echo => "Echo Lines",
            WaveformStyle.Skyline => "Skyline",
            WaveformStyle.Ribbon => "Ribbon",
            WaveformStyle.Hatching => "Hatching",
            WaveformStyle.Spiral => "Spirale",
            WaveformStyle.Sunburst => "Sunburst",
            WaveformStyle.Shape => "Form",
            WaveformStyle.Heartbeat => "Herzschlag",
            WaveformStyle.Mountains => "Gebirge",
            _ => style.ToString(),
        };
    }

    public static string Description(WaveformStyle style)
    {
        return style switch
        {
            WaveformStyle.Classic => "Durchgehende Hüllkurve",
            WaveformStyle.Minimalist => "Eine feine Linie",
            WaveformStyle.Bars => "Einzelne Balken",
            WaveformStyle.Organic => "Weiche Konturen",
            WaveformStyle.SingleSided => "Nur oberhalb der Linie",
            WaveformStyle.Radial => "Im Kreis angeordnet",
            WaveformStyle.Dots => "Punktraster wie Dotwork",
            WaveformStyle.StackedDots => "Gestapelte Punkte",
            WaveformStyle.Echo => "Linien, die nach außen abflachen",
            WaveformStyle.Skyline => "Eckige Stufen",
            WaveformStyle.Ribbon => "Verdrehtes Band",
            WaveformStyle.Hatching => "Diagonale Schraffur",
            WaveformStyle.Spiral => "Wie eine Schallplattenrille",
            WaveformStyle.Sunburst => "Strahlen um eine freie Mitte",
            WaveformStyle.Shape => "Herz, Unendlich oder eigene Linie",
            WaveformStyle.Heartbeat => "Aufnahme zwischen zwei Pulsen",
            WaveformStyle.Mountains => "Versetzte Bergketten",
            _ => string.Empty,
        };
    }

    public static string Time(double seconds)
    {
        var minutes = (int)(seconds / 60);
        return $"{minutes}:{seconds - minutes * 60:00.00}";
    }

    public static string Percent(double value)
    {
        return $"{value:0} %";
    }

    public static string Number(double value)
    {
        return $"{value:0.0}";
    }

    public static string Millimeters(double value)
    {
        return $"{value:0.00} mm";
    }

    /// <summary>HTML-Eingabefelder liefern und erwarten Zahlen immer mit Punkt.</summary>
    public static string Html(double value)
    {
        return value.ToString("0.###", CultureInfo.InvariantCulture);
    }

    public static bool TryParseHtml(object? value, out double number)
    {
        return double.TryParse(value as string, NumberStyles.Float, CultureInfo.InvariantCulture, out number)
            && double.IsFinite(number);
    }
}

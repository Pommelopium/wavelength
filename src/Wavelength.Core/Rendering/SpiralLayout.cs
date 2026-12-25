using Wavelength.Core.Design;

namespace Wavelength.Core.Rendering;

/// <summary>Maße einer Spirale mit gleichbleibendem Windungsabstand, von innen nach außen.</summary>
/// <param name="CenterX">Mittelpunkt.</param>
/// <param name="CenterY">Mittelpunkt.</param>
/// <param name="StartRadius">Radius der Mittellinie am inneren Ende.</param>
/// <param name="TurnPitch">Abstand zweier Windungen.</param>
/// <param name="Turns">Anzahl der Windungen.</param>
/// <param name="Reach">Größter Ausschlag zu jeder Seite der Mittellinie.</param>
public sealed record SpiralLayout(
    double CenterX,
    double CenterY,
    double StartRadius,
    double TurnPitch,
    int Turns,
    double Reach)
{
    /// <summary>Freiraum zwischen zwei Windungen, als Anteil am Windungsabstand.</summary>
    private const double TurnGapFraction = 0.12;

    public double SweepRadians => Turns * 2 * Math.PI;

    public double Length => StartRadius * SweepRadians + TurnPitch * SweepRadians * SweepRadians / (4 * Math.PI);

    public static SpiralLayout For(DesignSettings settings, Frame frame)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var maxRadius = Math.Max(1, Math.Min(frame.Width, frame.Height) / 2 - settings.LineWidth / 2);
        var innerRadius = maxRadius * Math.Clamp(settings.InnerRadiusPercent, 5, 90) / 100;
        var room = maxRadius - innerRadius;

        // Jede Windung braucht mindestens Platz für eine Linie und den Abstand zur nächsten.
        var line = settings.LineWidth + settings.MinGap;
        var turns = Math.Max(1, Math.Min(settings.LineCount, (int)(room / (2 * line)) - 1));
        var pitch = room / (turns + 1);
        var gap = settings.LineWidth + Math.Max(settings.MinGap, pitch * TurnGapFraction);
        var reach = Math.Max(0, pitch - gap) / 2 * Math.Clamp(settings.AmplitudePercent, 0, 100) / 100;

        return new SpiralLayout(
            frame.X + frame.Width / 2,
            frame.Y + frame.Height / 2,
            innerRadius + pitch / 2,
            pitch,
            turns,
            reach);
    }

    public double RadiusAt(double angle)
    {
        return StartRadius + TurnPitch * angle / (2 * Math.PI);
    }

    /// <summary>Winkel nach einer auf der Mittellinie zurückgelegten Strecke.</summary>
    public double AngleAt(double distance)
    {
        return (Math.Sqrt(StartRadius * StartRadius + TurnPitch * distance / Math.PI) - StartRadius) * 2 * Math.PI / TurnPitch;
    }

    /// <summary>Punkt der Spirale; der Winkel zählt ab 12 Uhr im Uhrzeigersinn.</summary>
    public Point PointAt(double angle, double offset)
    {
        var (sin, cos) = Math.SinCos(angle - Math.PI / 2);
        var radius = RadiusAt(angle) + offset;
        return new Point(CenterX + radius * cos, CenterY + radius * sin);
    }
}

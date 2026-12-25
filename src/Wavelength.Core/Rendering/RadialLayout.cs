using Wavelength.Core.Design;

namespace Wavelength.Core.Rendering;

/// <summary>Maße der kreisförmigen Darstellung.</summary>
public sealed record RadialLayout(
    double CenterX,
    double CenterY,
    double BaseRadius,
    double OutwardLength,
    double InwardLength,
    double SweepRadians)
{
    /// <summary>Anteil des Grundkreises, den nach innen gerichtete Ausschläge höchstens nutzen.</summary>
    private const double MaxInwardFraction = 0.85;

    public double InnermostRadius => BaseRadius - InwardLength;

    /// <summary>Beginn der Darstellung; eine Öffnung liegt mittig bei 12 Uhr.</summary>
    public double StartAngle => -Math.PI / 2 + (2 * Math.PI - SweepRadians) / 2;

    public double AngleAt(int index, int count)
    {
        // Beim geschlossenen Kreis darf der letzte Strahl nicht auf dem ersten liegen.
        var steps = SweepRadians < 2 * Math.PI ? Math.Max(1, count - 1) : count;
        return StartAngle + SweepRadians * index / steps;
    }

    public Point PointAt(double angle, double radius)
    {
        var (sin, cos) = Math.SinCos(angle);
        return new Point(CenterX + radius * cos, CenterY + radius * sin);
    }

    public static RadialLayout For(DesignSettings settings, Frame frame)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var maxRadius = Math.Max(1, Math.Min(frame.Width, frame.Height) / 2 - settings.LineWidth / 2);
        var baseRadius = maxRadius * Math.Clamp(settings.InnerRadiusPercent, 5, 95) / 100;
        var amplitude = Math.Clamp(settings.AmplitudePercent, 0, 100) / 100;
        var outward = (maxRadius - baseRadius) * amplitude;
        var inward = baseRadius * MaxInwardFraction * amplitude;
        var both = Math.Min(outward, inward);

        var (outwardLength, inwardLength) = settings.RadialDirection switch
        {
            RadialDirection.Outward => (outward, 0.0),
            RadialDirection.Inward => (0.0, inward),
            _ => (both, both),
        };

        return new RadialLayout(
            frame.X + frame.Width / 2,
            frame.Y + frame.Height / 2,
            baseRadius,
            outwardLength,
            inwardLength,
            (360 - Math.Clamp(settings.RadialGapDegrees, 0, 300)) * Math.PI / 180);
    }
}

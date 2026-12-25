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

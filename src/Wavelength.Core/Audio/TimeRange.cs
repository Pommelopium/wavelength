namespace Wavelength.Core.Audio;

/// <summary>Zeitabschnitt einer Aufnahme in Sekunden.</summary>
public readonly record struct TimeRange(double Start, double End)
{
    public double Duration => Math.Max(0, End - Start);

    public TimeRange ClampTo(double totalDuration)
    {
        var start = Math.Clamp(Start, 0, totalDuration);
        return new TimeRange(start, Math.Clamp(End, start, totalDuration));
    }
}

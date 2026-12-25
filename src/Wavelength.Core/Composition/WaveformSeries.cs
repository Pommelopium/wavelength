namespace Wavelength.Core.Composition;

/// <summary>
/// Darstellungsfertige Amplituden, normiert auf 0..1. <see cref="Upper"/> enthält die positiven,
/// <see cref="Lower"/> die Beträge der negativen Ausschläge.
/// </summary>
public sealed class WaveformSeries
{
    public WaveformSeries(IReadOnlyList<double> upper, IReadOnlyList<double> lower)
    {
        ArgumentNullException.ThrowIfNull(upper);
        ArgumentNullException.ThrowIfNull(lower);
        if (upper.Count != lower.Count)
        {
            throw new ArgumentException("Beide Seiten müssen gleich viele Werte enthalten.", nameof(lower));
        }

        Upper = upper;
        Lower = lower;
    }

    public IReadOnlyList<double> Upper { get; }

    public IReadOnlyList<double> Lower { get; }

    public int Count => Upper.Count;

    /// <summary>Größerer der beiden Ausschläge, Grundlage aller gespiegelten Darstellungen.</summary>
    public double Peak(int index)
    {
        return Math.Max(Upper[index], Lower[index]);
    }
}

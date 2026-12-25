using Wavelength.Core.Audio;

namespace Wavelength.Core.Composition;

/// <summary>Eine Aufnahme innerhalb der Komposition samt ihrer individuellen Bearbeitung.</summary>
public sealed record WaveformClip
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    public required PeakEnvelope Envelope { get; init; }

    public required TimeRange Selection { get; init; }

    public bool TrimSilence { get; init; }

    public double SilenceThresholdDb { get; init; } = -35;

    /// <summary>Höhe dieses Abschnitts im Verhältnis zu den anderen, in Prozent.</summary>
    public double GainPercent { get; init; } = 100;

    /// <summary>Pause bis zur nächsten Aufnahme in Sekunden.</summary>
    public double GapAfterSeconds { get; init; } = 0.2;

    /// <summary>Tatsächlich dargestellter Abschnitt, nach optionalem Entfernen der Stille.</summary>
    public TimeRange EffectiveRange
    {
        get
        {
            return TrimSilence
                ? SilenceDetector.Trim(Envelope, Selection, SilenceThresholdDb)
                : Selection.ClampTo(Envelope.Duration);
        }
    }
}

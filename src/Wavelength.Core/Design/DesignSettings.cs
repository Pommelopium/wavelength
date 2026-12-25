namespace Wavelength.Core.Design;

public enum WaveformStyle
{
    Classic,
    Minimalist,
    Bars,
    Organic,
    SingleSided,
    Radial,
}

public enum BackgroundMode
{
    White,
    Black,
    Custom,
    Transparent,
}

public enum SymmetryMode
{
    /// <summary>Beide Seiten zeigen denselben, größeren Ausschlag.</summary>
    Mirrored,

    /// <summary>Positive und negative Ausschläge wie gemessen.</summary>
    Natural,

    UpperOnly,

    LowerOnly,
}

public enum RadialDirection
{
    Outward,
    Inward,
    Both,
}

/// <summary>
/// Vollständige Beschreibung einer Gestaltung. Längen sind Zeichnungseinheiten: Jede Grafik ist
/// <see cref="CanvasWidth"/> Einheiten breit, unabhängig von der späteren Ausgabegröße.
/// </summary>
public sealed record DesignSettings
{
    public const double CanvasWidth = 1000;

    public WaveformStyle Style { get; init; } = WaveformStyle.Classic;

    public string Color { get; init; } = "#16131f";

    public BackgroundMode Background { get; init; } = BackgroundMode.White;

    public string CustomBackground { get; init; } = "#e9e4f5";

    public double LineWidth { get; init; } = 1.5;

    public double AmplitudePercent { get; init; } = 90;

    public int Detail { get; init; } = 320;

    public double SmoothingPercent { get; init; }

    public double BarWidth { get; init; } = 7;

    public double BarGap { get; init; } = 6;

    public bool RoundCaps { get; init; } = true;

    public bool Filled { get; init; } = true;

    public bool ShowBaseline { get; init; }

    public SymmetryMode Symmetry { get; init; } = SymmetryMode.Mirrored;

    /// <summary>Breite geteilt durch Höhe.</summary>
    public double AspectRatio { get; init; } = 3;

    public double InnerRadiusPercent { get; init; } = 45;

    public RadialDirection RadialDirection { get; init; } = RadialDirection.Outward;

    public double RadialGapDegrees { get; init; }

    public double MarginPercent { get; init; } = 5;

    public bool FlipHorizontal { get; init; }

    public bool FlipVertical { get; init; }

    public TattooSettings Tattoo { get; init; } = new();

    public double CanvasHeight => CanvasWidth / Math.Clamp(AspectRatio, 0.2, 12);

    public string? BackgroundColor
    {
        get
        {
            return Background switch
            {
                BackgroundMode.White => "#ffffff",
                BackgroundMode.Black => "#000000",
                BackgroundMode.Custom => CustomBackground,
                _ => null,
            };
        }
    }
}

public sealed record TattooSettings
{
    public bool Enabled { get; init; }

    /// <summary>Geplante Breite auf der Haut in Millimetern.</summary>
    public double WidthMm { get; init; } = 120;

    public double MinLineMm { get; init; } = 0.35;

    public double MinGapMm { get; init; } = 0.6;

    public double SimplifyPercent { get; init; }

    public double UnitsPerMm => DesignSettings.CanvasWidth / WidthMm;
}

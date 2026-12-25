namespace Wavelength.Core.Design;

public static class StylePresets
{
    /// <summary>Sinnvolle Ausgangswerte für einen Stil.</summary>
    public static DesignSettings For(WaveformStyle style)
    {
        var settings = new DesignSettings { Style = style };
        return style switch
        {
            WaveformStyle.Minimalist => settings with
            {
                LineWidth = 2, Detail = 110, SmoothingPercent = 5,
            },
            WaveformStyle.Organic => settings with
            {
                LineWidth = 1.5, Detail = 160, SmoothingPercent = 45,
            },
            WaveformStyle.SingleSided => settings with
            {
                LineWidth = 2.5, Detail = 160, SmoothingPercent = 15, AspectRatio = 5, Filled = false, ShowBaseline = true,
            },
            WaveformStyle.Radial => settings with
            {
                LineWidth = 4, Detail = 180, SmoothingPercent = 5, AspectRatio = 1,
            },
            WaveformStyle.Dots => settings with
            {
                LineWidth = 2.5, BarWidth = 13, BarGap = 2,
            },
            WaveformStyle.StackedDots => settings with
            {
                BarWidth = 9, BarGap = 5,
            },
            WaveformStyle.Echo => settings with
            {
                LineWidth = 2, Detail = 90, SmoothingPercent = 35, LineCount = 5, AspectRatio = 2, Filled = false,
            },
            WaveformStyle.Skyline => settings with
            {
                Detail = 56, Symmetry = SymmetryMode.UpperOnly,
            },
            WaveformStyle.Ribbon => settings with
            {
                LineWidth = 2.5, Detail = 30, SmoothingPercent = 5, AspectRatio = 4,
            },
            WaveformStyle.Hatching => settings with
            {
                LineWidth = 2, Detail = 160, SmoothingPercent = 15, BarGap = 6,
            },
            WaveformStyle.Spiral => settings with
            {
                LineWidth = 4, Detail = 460, LineCount = 4, InnerRadiusPercent = 15, AspectRatio = 1,
            },
            WaveformStyle.Sunburst => settings with
            {
                LineWidth = 2, Detail = 72, InnerRadiusPercent = 45, AspectRatio = 1, ShowBaseline = true,
            },
            WaveformStyle.Shape => settings with
            {
                LineWidth = 4, Detail = 190, AspectRatio = 1, ShowBaseline = true,
            },
            WaveformStyle.Heartbeat => settings with
            {
                LineWidth = 3, Detail = 60, AspectRatio = 4,
            },
            WaveformStyle.Mountains => settings with
            {
                LineWidth = 2, Detail = 80, LineCount = 20, AspectRatio = 1,
            },
            _ => settings,
        };
    }

    /// <summary>Wählt eine Leitlinie samt dazu passendem Bildformat.</summary>
    public static DesignSettings WithShape(DesignSettings current, ShapeKind shape)
    {
        ArgumentNullException.ThrowIfNull(current);

        return current with { Shape = shape, AspectRatio = shape == ShapeKind.Heart ? 1 : 2 };
    }

    /// <summary>
    /// Wechselt zu <paramref name="target"/> und behält alles bei, was nicht vom Stil abhängt
    /// (Farben, Rand, Spiegelung, Tattoo-Einstellungen).
    /// </summary>
    public static DesignSettings SwitchTo(DesignSettings current, DesignSettings target)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(target);

        return target with
        {
            Color = current.Color,
            Background = current.Background,
            CustomBackground = current.CustomBackground,
            MarginPercent = current.MarginPercent,
            FlipHorizontal = current.FlipHorizontal,
            FlipVertical = current.FlipVertical,
            Tattoo = current.Tattoo,
        };
    }
}

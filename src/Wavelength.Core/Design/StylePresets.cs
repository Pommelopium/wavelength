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
            _ => settings,
        };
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

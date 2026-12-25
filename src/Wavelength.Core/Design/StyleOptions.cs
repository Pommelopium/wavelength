namespace Wavelength.Core.Design;

/// <summary>Einstellungen, die nicht bei jedem Stil eine Wirkung haben.</summary>
[Flags]
public enum StyleOptions
{
    None = 0,
    LineWidth = 1 << 0,
    Detail = 1 << 1,
    BarWidth = 1 << 2,
    BarGap = 1 << 3,
    LineCount = 1 << 4,
    Symmetry = 1 << 5,
    Filled = 1 << 6,
    RoundCaps = 1 << 7,
    Baseline = 1 << 8,
    InnerRadius = 1 << 9,
    RadialGap = 1 << 10,
    RadialDirection = 1 << 11,
    Shape = 1 << 12,
}

public static class StyleOptionsExtensions
{
    private const StyleOptions Line = StyleOptions.LineWidth | StyleOptions.Detail | StyleOptions.Baseline;
    private const StyleOptions Columns = StyleOptions.BarWidth | StyleOptions.BarGap | StyleOptions.Symmetry | StyleOptions.Baseline;

    public static StyleOptions Options(this WaveformStyle style)
    {
        return style switch
        {
            WaveformStyle.Classic or WaveformStyle.Organic or WaveformStyle.Skyline or WaveformStyle.Ribbon =>
                Line | StyleOptions.Symmetry | StyleOptions.Filled,
            WaveformStyle.Minimalist or WaveformStyle.Heartbeat => Line | StyleOptions.Symmetry | StyleOptions.RoundCaps,
            WaveformStyle.Bars or WaveformStyle.StackedDots => Columns | StyleOptions.RoundCaps,
            WaveformStyle.Dots => Columns | StyleOptions.LineWidth,
            WaveformStyle.SingleSided => Line | StyleOptions.Filled,
            WaveformStyle.Radial => Line | StyleOptions.RoundCaps | StyleOptions.InnerRadius | StyleOptions.RadialGap | StyleOptions.RadialDirection,
            WaveformStyle.Echo => Line | StyleOptions.LineCount | StyleOptions.Symmetry | StyleOptions.Filled,
            WaveformStyle.Hatching => Line | StyleOptions.BarGap | StyleOptions.Symmetry,
            WaveformStyle.Spiral => Line | StyleOptions.LineCount | StyleOptions.InnerRadius | StyleOptions.RoundCaps,
            WaveformStyle.Sunburst => Line | StyleOptions.Filled | StyleOptions.InnerRadius | StyleOptions.RadialGap,
            WaveformStyle.Shape => Line | StyleOptions.Shape | StyleOptions.Symmetry | StyleOptions.RoundCaps,
            WaveformStyle.Mountains => StyleOptions.LineWidth | StyleOptions.Detail | StyleOptions.LineCount | StyleOptions.RoundCaps,
            _ => StyleOptions.None,
        };
    }
}

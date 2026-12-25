using Wavelength.Core.Design;

namespace Wavelength.Core.Rendering;

/// <summary>Zeichenfläche abzüglich Bildrand.</summary>
public readonly record struct Frame(double X, double Y, double Width, double Height)
{
    public double Right => X + Width;

    public double Bottom => Y + Height;

    public static Frame For(DesignSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        // Der Rand ist auf allen Seiten gleich breit, darf flache Formate aber nicht vollständig füllen.
        var height = settings.CanvasHeight;
        var margin = Math.Min(DesignSettings.CanvasWidth * settings.MarginPercent / 100, height * 0.4);
        return new Frame(margin, margin, DesignSettings.CanvasWidth - 2 * margin, height - 2 * margin);
    }

    /// <summary>Verkleinert die Fläche, damit Striche nicht über den Rand hinausragen.</summary>
    public Frame Inset(double amount)
    {
        return new Frame(
            X + amount,
            Y + amount,
            Math.Max(0.01, Width - 2 * amount),
            Math.Max(0.01, Height - 2 * amount));
    }
}

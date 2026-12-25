namespace Wavelength.Core.Rendering;

/// <summary>
/// Auflösungsunabhängige Zeichnung. Vorschau, PNG und SVG entstehen alle aus derselben Szene,
/// deshalb können sie nicht voneinander abweichen.
/// </summary>
public sealed record WaveformScene(
    double Width,
    double Height,
    string Color,
    string? Background,
    IReadOnlyList<ScenePath> Paths);

/// <param name="Data">Pfad in SVG-Syntax.</param>
/// <param name="Filled">Fläche füllen.</param>
/// <param name="StrokeWidth">Strichstärke, 0 = keine Kontur.</param>
/// <param name="RoundCaps">Runde statt gerader Linienenden.</param>
public sealed record ScenePath(string Data, bool Filled, double StrokeWidth, bool RoundCaps);

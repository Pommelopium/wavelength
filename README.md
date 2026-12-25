# Audio Waveform Designer

Erzeugt aus Sprachaufnahmen Wellenformen für Tattoos, Schmuck und Druck. Die Anwendung läuft als
Blazor WebAssembly vollständig im Browser; es gibt kein Backend, und Aufnahmen verlassen das Gerät nicht.

## Starten

Voraussetzung ist das .NET 10 SDK.

```
dotnet run --project src/Wavelength.Web      # http://localhost:5264
dotnet test                                  # automatisierte Tests
dotnet publish src/Wavelength.Web -c Release # statische Dateien für beliebiges Webhosting
```

## Online

https://pommelopium.github.io/wavelength/

Jeder Push auf `main` testet und veröffentlicht die Anwendung über `.github/workflows/pages.yml`. Einmalig nötig
ist im Repository unter *Settings → Pages → Source* die Auswahl **GitHub Actions**.

## Aufbau

| Projekt | Aufgabe |
| --- | --- |
| `src/Wavelength.Core` | Audioanalyse, Komposition, Gestaltung und Rendering, ohne Browser-Abhängigkeit |
| `src/Wavelength.Web` | Oberfläche und Browserzugriff (Web Audio API, Canvas, Download) |
| `tests/Wavelength.Core.Tests` | Tests für Analyse und Rendering |

Ablauf: Datei → `PeakEnvelope` (gemessene Extremwerte je Zeitfenster) → `WaveformSeries` (normierte
Amplituden aller Aufnahmen) → `WaveformScene` (Pfade) → Vorschau, PNG und SVG.

Vorschau und PNG nutzen dieselbe Zeichenroutine, das SVG dieselben Pfade.

## Erweitern

- **Neuer Stil:** `IWaveformRenderer` implementieren, in `WaveformDesigner` registrieren und in `StyleOptions` festlegen,
  welche Einstellungen er nutzt.
- **Projekte speichern:** `DesignSettings` ist ein unveränderlicher Record und lässt sich direkt serialisieren.
- **Neue Form (wie Herz oder Unendlich):** `ShapeKind` ergänzen und den Umriss in `GuidePath` beschreiben.

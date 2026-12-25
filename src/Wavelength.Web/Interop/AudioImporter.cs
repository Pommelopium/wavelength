using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
using Wavelength.Core.Audio;
using Wavelength.Core.Composition;

namespace Wavelength.Web.Interop;

/// <summary>Fehler beim Einlesen mit einer für Benutzer verständlichen Meldung.</summary>
public sealed class AudioImportException(string message, Exception? innerException = null)
    : Exception(message, innerException);

/// <summary>
/// Dekodiert Dateien über die Web Audio API und reicht die Abtastwerte blockweise an die Analyse
/// weiter. Die Rohdaten werden danach sofort freigegeben.
/// </summary>
public sealed class AudioImporter
{
    private const int BlockSize = 1 << 18;

    public async Task<WaveformClip> ImportAsync(string fileId, Action<double> onProgress)
    {
        var name = Browser.GetFileName(fileId);
        try
        {
            await Browser.DecodeAsync(fileId);
            var envelope = await AnalyzeAsync(fileId, onProgress);
            return new WaveformClip
            {
                Id = fileId,
                Name = Path.GetFileNameWithoutExtension(name),
                Envelope = envelope,
                Selection = new TimeRange(0, envelope.Duration),
            };
        }
        catch (JSException exception)
        {
            Browser.ReleaseFile(fileId);
            throw new AudioImportException(Describe(name, exception.Message), exception);
        }
        finally
        {
            Browser.ReleaseSamples(fileId);
        }
    }

    private static async Task<PeakEnvelope> AnalyzeAsync(string fileId, Action<double> onProgress)
    {
        var sampleCount = Browser.GetSampleCount(fileId);
        var channels = Browser.GetChannelCount(fileId);
        var builder = new PeakEnvelopeBuilder(Browser.GetSampleRate(fileId), sampleCount);
        var buffer = new float[Math.Min(BlockSize, sampleCount)];

        for (var offset = 0; offset < sampleCount; offset += buffer.Length)
        {
            var length = Math.Min(buffer.Length, sampleCount - offset);
            for (var channel = 0; channel < channels; channel++)
            {
                Browser.ReadSamples(fileId, channel, offset, MemoryMarshal.AsBytes(buffer.AsSpan(0, length)));
                builder.AddBlock(offset, buffer.AsSpan(0, length));
            }

            onProgress((double)(offset + length) / sampleCount);

            // Dem Browser Gelegenheit geben, die Oberfläche zu aktualisieren.
            await Task.Delay(1);
        }

        return builder.Build();
    }

    private static string Describe(string name, string error)
    {
        if (error.Contains("empty", StringComparison.Ordinal))
        {
            return $"„{name}“ enthält keine Audiodaten.";
        }

        if (error.Contains("memory", StringComparison.Ordinal))
        {
            return $"„{name}“ ist zu groß für den verfügbaren Arbeitsspeicher. Kürze die Aufnahme und lade sie erneut.";
        }

        return $"„{name}“ lässt sich nicht lesen. Dein Browser unterstützt das Format nicht oder die Datei ist beschädigt. MP3 und WAV funktionieren überall.";
    }
}

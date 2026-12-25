using System.Runtime.InteropServices.JavaScript;

namespace Wavelength.Web.Interop;

/// <summary>Zugriff auf Browserfunktionen aus <c>wwwroot/js/studio.js</c>.</summary>
internal static partial class Browser
{
    private const string Module = "studio";

    public static async Task LoadAsync()
    {
        await JSHost.ImportAsync(Module, "../js/studio.js");
    }

    /// <summary>Übernimmt die im Dateifeld gewählten Dateien und liefert ihre Kennungen.</summary>
    [JSImport("takeFiles", Module)]
    public static partial string[] TakeFiles(string inputId);

    [JSImport("fileName", Module)]
    public static partial string GetFileName(string id);

    [JSImport("objectUrl", Module)]
    public static partial string GetObjectUrl(string id);

    [JSImport("decode", Module)]
    public static partial Task DecodeAsync(string id);

    [JSImport("sampleRate", Module)]
    public static partial int GetSampleRate(string id);

    [JSImport("sampleCount", Module)]
    public static partial int GetSampleCount(string id);

    [JSImport("channelCount", Module)]
    public static partial int GetChannelCount(string id);

    [JSImport("readSamples", Module)]
    public static partial void ReadSamples(
        string id,
        int channel,
        int offset,
        [JSMarshalAs<JSType.MemoryView>] Span<byte> target);

    [JSImport("releaseSamples", Module)]
    public static partial void ReleaseSamples(string id);

    [JSImport("releaseFile", Module)]
    public static partial void ReleaseFile(string id);

    [JSImport("attachPlayer", Module)]
    public static partial void AttachPlayer(string audioId, string playheadId, double duration);

    [JSImport("playRange", Module)]
    public static partial void PlayRange(string audioId, double start, double end);

    [JSImport("observeSize", Module)]
    public static partial void ObserveSize(
        string elementId,
        [JSMarshalAs<JSType.Function<JSType.Number, JSType.Number>>] Action<double, double> onResize);

    [JSImport("drawPreview", Module)]
    public static partial void DrawPreview(string canvasId, string sceneJson, double cssWidth);

    [JSImport("exportPng", Module)]
    public static partial Task ExportPngAsync(string sceneJson, int width, string fileName);

    [JSImport("exportText", Module)]
    public static partial void ExportText(string content, string mimeType, string fileName);
}

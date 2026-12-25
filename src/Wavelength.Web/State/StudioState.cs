using Wavelength.Core.Composition;
using Wavelength.Core.Design;
using Wavelength.Core.Rendering;
using Wavelength.Web.Interop;

namespace Wavelength.Web.State;

/// <summary>Gemeinsamer Zustand der Oberfläche: Aufnahmen, Gestaltung und die daraus berechnete Zeichnung.</summary>
public sealed class StudioState(AudioImporter importer)
{
    private readonly List<WaveformClip> _clips = [];
    private readonly Dictionary<WaveformStyle, DesignSettings> _styleMemory = [];

    public event Action? Changed;

    public IReadOnlyList<WaveformClip> Clips => _clips;

    public WaveformClip? SelectedClip { get; private set; }

    public DesignSettings Settings { get; private set; } = StylePresets.For(WaveformStyle.Classic);

    public bool MatchLoudness { get; private set; } = true;

    /// <summary>Breite der PNG-Datei in Pixeln.</summary>
    public int ExportWidth { get; private set; } = 2000;

    public int ExportHeight => Math.Max(1, (int)Math.Round(ExportWidth / DesignSettings.CanvasWidth * Settings.CanvasHeight));

    /// <summary>Aktuelle Zeichnung oder <c>null</c>, solange keine Aufnahme geladen ist.</summary>
    public DesignResult? Result { get; private set; }

    public string? BusyMessage { get; private set; }

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public async Task ImportAsync(IReadOnlyList<string> fileIds)
    {
        var errors = new List<string>();
        Errors = [];

        for (var i = 0; i < fileIds.Count; i++)
        {
            var name = Browser.GetFileName(fileIds[i]);
            SetBusy($"„{name}“ wird gelesen …");
            try
            {
                var clip = await importer.ImportAsync(
                    fileIds[i],
                    progress => SetBusy($"„{name}“ wird analysiert … {progress:P0}"));
                _clips.Add(clip);
                SelectedClip = clip;
                Rebuild();
            }
            catch (AudioImportException exception)
            {
                errors.Add(exception.Message);
            }
        }

        Errors = errors;
        SetBusy(null);
    }

    public void ReportError(string message)
    {
        Errors = [message];
        Changed?.Invoke();
    }

    public void DismissErrors()
    {
        Errors = [];
        Changed?.Invoke();
    }

    public void Select(WaveformClip clip)
    {
        SelectedClip = clip;
        Changed?.Invoke();
    }

    public void UpdateClip(WaveformClip clip)
    {
        var index = _clips.FindIndex(existing => existing.Id == clip.Id);
        if (index < 0)
        {
            return;
        }

        _clips[index] = clip;
        if (SelectedClip?.Id == clip.Id)
        {
            SelectedClip = clip;
        }

        RebuildAndNotify();
    }

    public void MoveClip(WaveformClip clip, int offset)
    {
        var from = _clips.IndexOf(clip);
        var to = from + offset;
        if (from < 0 || to < 0 || to >= _clips.Count)
        {
            return;
        }

        (_clips[from], _clips[to]) = (_clips[to], _clips[from]);
        RebuildAndNotify();
    }

    public void RemoveClip(WaveformClip clip)
    {
        var index = _clips.IndexOf(clip);
        if (index < 0)
        {
            return;
        }

        _clips.RemoveAt(index);
        Browser.ReleaseFile(clip.Id);
        if (SelectedClip?.Id == clip.Id)
        {
            SelectedClip = _clips.ElementAtOrDefault(Math.Min(index, _clips.Count - 1));
        }

        RebuildAndNotify();
    }

    public void SetMatchLoudness(bool value)
    {
        MatchLoudness = value;
        RebuildAndNotify();
    }

    public void SetExportWidth(int value)
    {
        ExportWidth = value;
        Changed?.Invoke();
    }

    public void Update(Func<DesignSettings, DesignSettings> change)
    {
        Settings = change(Settings);
        RebuildAndNotify();
    }

    public void SelectStyle(WaveformStyle style)
    {
        if (style == Settings.Style)
        {
            return;
        }

        _styleMemory[Settings.Style] = Settings;
        var target = _styleMemory.GetValueOrDefault(style) ?? StylePresets.For(style);
        Settings = StylePresets.SwitchTo(Settings, target);
        RebuildAndNotify();
    }

    public void ResetStyle()
    {
        Settings = StylePresets.SwitchTo(Settings, StylePresets.For(Settings.Style));
        RebuildAndNotify();
    }

    private void SetBusy(string? message)
    {
        BusyMessage = message;
        Changed?.Invoke();
    }

    private void RebuildAndNotify()
    {
        Rebuild();
        Changed?.Invoke();
    }

    private void Rebuild()
    {
        Result = _clips.Count == 0 ? null : WaveformDesigner.Render(_clips, Settings, MatchLoudness);
    }
}

using Microsoft.AspNetCore.Components;

namespace Wavelength.Web.State;

/// <summary>Basisklasse für Komponenten, die sich bei jeder Zustandsänderung neu zeichnen.</summary>
public abstract class StudioComponent : ComponentBase, IDisposable
{
    [Inject]
    protected StudioState State { get; set; } = default!;

    public void Dispose()
    {
        State.Changed -= StateHasChanged;
        GC.SuppressFinalize(this);
    }

    protected override void OnInitialized()
    {
        State.Changed += StateHasChanged;
    }
}

using Microsoft.AspNetCore.Components;
using Powerlifting.Web.Services;

namespace Powerlifting.Web.Components;

/// <summary>Base for components that re-render whenever the shared app state changes.</summary>
public abstract class StatefulComponent : ComponentBase, IDisposable
{
    [Inject] protected AppState State { get; set; } = default!;

    protected override void OnInitialized() => State.Changed += OnStateChanged;

    private void OnStateChanged() => InvokeAsync(StateHasChanged);

    public virtual void Dispose()
    {
        State.Changed -= OnStateChanged;
        GC.SuppressFinalize(this);
    }
}

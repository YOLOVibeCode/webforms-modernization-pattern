using System.ComponentModel;
using Microsoft.AspNetCore.Components;

namespace Acme.OrderDesk.App.Components;

/// <summary>A page: markup and bindings over its view model, drawn again when the view model says it changed.</summary>
public abstract class ViewModelPage<TViewModel> : ComponentBase, IDisposable
    where TViewModel : INotifyPropertyChanged
{
    [Inject]
    protected TViewModel Vm { get; set; } = default!;

    protected override void OnInitialized() => Vm.PropertyChanged += Changed;

    public void Dispose() => Vm.PropertyChanged -= Changed;

    private void Changed(object? sender, PropertyChangedEventArgs e) => InvokeAsync(StateHasChanged);
}

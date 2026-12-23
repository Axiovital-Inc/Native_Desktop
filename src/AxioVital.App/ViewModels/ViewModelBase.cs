using CommunityToolkit.Mvvm.ComponentModel;

namespace AxioVital.App.ViewModels;

/// <summary>
/// Base class for all MVVM presentation view models.
/// </summary>
public abstract partial class ViewModelBase : ObservableObject
{
    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _statusMessage = string.Empty;
}


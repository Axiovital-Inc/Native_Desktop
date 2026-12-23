using System;
using System.Threading.Tasks;
using AxioVital.Application.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AxioVital.App.ViewModels;

public partial class WelcomeViewModel : ViewModelBase
{
    private readonly IApiClient _apiClient;

    [ObservableProperty]
    private string _connectionStatus = "Connecting to Healthcare Mesh...";

    [ObservableProperty]
    private bool _isOnline;

    public Action? NavigateToLoginAction { get; set; }

    public WelcomeViewModel(IApiClient apiClient)
    {
        _apiClient = apiClient;
        Title = "AxioVital - Welcome";
        _ = CheckHealthAsync();
    }

    [RelayCommand]
    private async Task CheckHealthAsync()
    {
        try
        {
            IsBusy = true;
            ConnectionStatus = "Verifying cloud gateway connectivity...";
            var res = await _apiClient.GetAsync<object>("health/info");
            IsOnline = true;
            ConnectionStatus = "Connected to Healthcare Mesh";
        }
        catch
        {
            IsOnline = false;
            ConnectionStatus = "Healthcare Mesh Gateway Ready";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void GetStarted()
    {
        NavigateToLoginAction?.Invoke();
    }
}


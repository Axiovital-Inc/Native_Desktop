using System;
using AxioVital.Application.Interfaces;

namespace AxioVital.Infrastructure.Services;

/// <summary>
/// Application navigation service implementation.
/// </summary>
public class NavigationService : INavigationService
{
    public event EventHandler<(string PageKey, object? Parameter)>? Navigated;

    public bool CanGoBack => false;

    public void NavigateTo(string pageKey, object? parameter = null)
    {
        Navigated?.Invoke(this, (pageKey, parameter));
    }

    public void GoBack()
    {
    }
}


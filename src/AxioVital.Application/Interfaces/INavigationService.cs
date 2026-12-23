using System;

namespace AxioVital.Application.Interfaces;

public interface INavigationService
{
    void NavigateTo(string pageKey, object? parameter = null);
    bool CanGoBack { get; }
    void GoBack();
}

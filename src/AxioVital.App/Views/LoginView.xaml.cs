using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AxioVital.App.ViewModels;

namespace AxioVital.App.Views;

public partial class LoginView : UserControl
{
    public LoginView()
    {
        InitializeComponent();
        this.Loaded += (s, e) =>
        {
            if (UserComboBox.SelectedIndex < 0 && UserComboBox.Items.Count > 0)
            {
                UserComboBox.SelectedIndex = 0;
            }
            PasswordBoxControl.Password = "DevAdmin!2026#Secure";

            if (DataContext is LoginViewModel vm)
            {
                vm.Password = PasswordBoxControl.Password;
                if (string.IsNullOrWhiteSpace(vm.SelectedUser) && UserComboBox.SelectedItem != null)
                {
                    vm.SelectedUser = UserComboBox.SelectedItem.ToString()!;
                }
            }

            UserComboBox?.Focus();
        };
    }

    private void LoginView_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is LoginViewModel vm)
        {
            if (vm.LoginCommand.CanExecute(null))
            {
                vm.LoginCommand.Execute(null);
            }
        }
    }

    private void UserComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DataContext is LoginViewModel vm && sender is ComboBox cb)
        {
            string? user = cb.SelectedItem as string ?? cb.Text;
            if (!string.IsNullOrWhiteSpace(user))
            {
                vm.SelectedUser = user;
                if (user.Contains("admin", StringComparison.OrdinalIgnoreCase))
                {
                    PasswordBoxControl.Password = "DevAdmin!2026#Secure";
                }
                else if (user.Contains("provider", StringComparison.OrdinalIgnoreCase) || user.Contains("vance", StringComparison.OrdinalIgnoreCase))
                {
                    PasswordBoxControl.Password = "DevProvider!2026#";
                }
                else if (user.Contains("operator", StringComparison.OrdinalIgnoreCase))
                {
                    PasswordBoxControl.Password = "DevOperator!2026#";
                }
                else if (user.Contains("Stewart", StringComparison.OrdinalIgnoreCase))
                {
                    PasswordBoxControl.Password = "Stewart@Cardio2026";
                }
                else if (user.Contains("Sharma", StringComparison.OrdinalIgnoreCase))
                {
                    PasswordBoxControl.Password = "Sharma@Internal2026";
                }
                else if (user.Contains("Iyer", StringComparison.OrdinalIgnoreCase))
                {
                    PasswordBoxControl.Password = "Iyer@Surgeon2026";
                }
                else if (user.Contains("Jenkins", StringComparison.OrdinalIgnoreCase))
                {
                    PasswordBoxControl.Password = "Nurse@ICU2026";
                }
                else
                {
                    PasswordBoxControl.Password = "DevAdmin!2026#Secure";
                }

                vm.Password = PasswordBoxControl.Password;
            }
        }
    }

    private void PasswordBoxControl_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is LoginViewModel vm && sender is PasswordBox pb)
        {
            vm.Password = pb.Password;
        }
    }

    private void PasswordBoxControl_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is LoginViewModel vm)
        {
            if (vm.LoginCommand.CanExecute(null))
            {
                vm.LoginCommand.Execute(null);
            }
        }
    }
}


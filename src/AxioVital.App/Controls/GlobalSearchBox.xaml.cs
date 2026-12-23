using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace AxioVital.App.Controls;

public partial class GlobalSearchBox : UserControl
{
    public static readonly RoutedEvent SearchSubmittedEvent = EventManager.RegisterRoutedEvent(
        nameof(SearchSubmitted), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(GlobalSearchBox));

    public event RoutedEventHandler SearchSubmitted
    {
        add => AddHandler(SearchSubmittedEvent, value);
        remove => RemoveHandler(SearchSubmittedEvent, value);
    }

    public string Query
    {
        get => SearchInput.Text;
        set => SearchInput.Text = value;
    }

    public GlobalSearchBox()
    {
        InitializeComponent();
        SearchInput.TextChanged += (s, e) =>
        {
            PlaceholderText.Visibility = string.IsNullOrEmpty(SearchInput.Text) ? Visibility.Visible : Visibility.Collapsed;
        };
    }

    public void FocusSearchBox()
    {
        this.Dispatcher.InvokeAsync(() =>
        {
            SearchInput.Focus();
            SearchInput.SelectAll();
            Keyboard.Focus(SearchInput);
        }, System.Windows.Threading.DispatcherPriority.Input);
    }

    private void SearchBorder_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        FocusSearchBox();
    }

    private void SearchInput_GotFocus(object sender, RoutedEventArgs e)
    {
        SearchBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#38BDF8"));
        SearchBorder.BorderThickness = new Thickness(1.5);
    }

    private void SearchInput_LostFocus(object sender, RoutedEventArgs e)
    {
        SearchBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#334155"));
        SearchBorder.BorderThickness = new Thickness(1.0);
    }

    private void SearchInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            RaiseEvent(new RoutedEventArgs(SearchSubmittedEvent));
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            if (!string.IsNullOrEmpty(SearchInput.Text))
            {
                SearchInput.Text = string.Empty;
            }
            else
            {
                Keyboard.ClearFocus();
            }
            e.Handled = true;
        }
    }
}


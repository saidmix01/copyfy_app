using System;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media;

namespace Copyfy.Views;

public partial class GeneralSettingsModal : UserControl
{
    public event EventHandler? CloseRequested;
    public event EventHandler? BackRequested;
    
    private bool _startMinimized = false;
    
    public GeneralSettingsModal()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
    
    private void OnBackClick(object? sender, RoutedEventArgs e)
    {
        BackRequested?.Invoke(this, EventArgs.Empty);
        e.Handled = true;
    }
    
    private void OnCloseClick(object? sender, RoutedEventArgs e)
    {
        CloseRequested?.Invoke(this, EventArgs.Empty);
        e.Handled = true;
    }
    
    private void OnShortcutKeyClick(object? sender, RoutedEventArgs e)
    {
        var button = sender as Button;
        if (button != null)
        {
            // TODO: Implementar captura de teclas
            // Por ahora solo mostramos un mensaje
            button.Content = "...";
        }
        e.Handled = true;
    }
    
    private void OnLanguageClick(object? sender, RoutedEventArgs e)
    {
        var button = sender as Button;
        if (button == null) return;
        
        var englishButton = this.FindControl<Button>("EnglishButton");
        var spanishButton = this.FindControl<Button>("SpanishButton");
        
        if (button == englishButton)
        {
            // Cambiar a inglés
            englishButton.Background = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse("#4A9EFF"));
            englishButton.BorderBrush = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse("#4A9EFF"));
            englishButton.Foreground = Avalonia.Media.Brushes.White;
            
            spanishButton!.Background = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse("#1E1E1E"));
            spanishButton.BorderBrush = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse("#3A3A3A"));
            spanishButton.Foreground = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse("#E0E0E0"));
        }
        else if (button == spanishButton)
        {
            // Cambiar a español
            spanishButton.Background = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse("#4A9EFF"));
            spanishButton.BorderBrush = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse("#4A9EFF"));
            spanishButton.Foreground = Avalonia.Media.Brushes.White;
            
            englishButton!.Background = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse("#1E1E1E"));
            englishButton.BorderBrush = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse("#3A3A3A"));
            englishButton.Foreground = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse("#E0E0E0"));
        }
        
        e.Handled = true;
    }
    
    private void OnResetColorsClick(object? sender, RoutedEventArgs e)
    {
        // TODO: Implementar lógica para resetear colores
        e.Handled = true;
    }
    
    private void OnPrimaryColorClick(object? sender, Avalonia.Input.PointerPressedEventArgs e)
    {
        // TODO: Abrir selector de color
        e.Handled = true;
    }
    
    private void OnSecondaryColorClick(object? sender, Avalonia.Input.PointerPressedEventArgs e)
    {
        // TODO: Abrir selector de color
        e.Handled = true;
    }
    
    private void OnAppBackgroundColorClick(object? sender, Avalonia.Input.PointerPressedEventArgs e)
    {
        // TODO: Abrir selector de color
        e.Handled = true;
    }
    
    private void OnBaseBackgroundColorClick(object? sender, Avalonia.Input.PointerPressedEventArgs e)
    {
        // TODO: Abrir selector de color
        e.Handled = true;
    }
    
    private void OnToggleClick(object? sender, Avalonia.Input.PointerPressedEventArgs e)
    {
        _startMinimized = !_startMinimized;
        
        var toggleBorder = this.FindControl<Border>("ToggleBorder");
        var toggleCircle = this.FindControl<Ellipse>("ToggleCircle");
        
        if (toggleBorder != null && toggleCircle != null)
        {
            if (_startMinimized)
            {
                toggleBorder.Background = new SolidColorBrush(Color.Parse("#4A9EFF"));
                toggleCircle.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right;
                toggleCircle.Margin = new Avalonia.Thickness(0, 0, 3, 0);
            }
            else
            {
                toggleBorder.Background = new SolidColorBrush(Color.Parse("#3A3A3A"));
                toggleCircle.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left;
                toggleCircle.Margin = new Avalonia.Thickness(3, 0, 0, 0);
            }
        }
        
        e.Handled = true;
    }
}

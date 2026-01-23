using System;
using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;

namespace Copyfy.Views;

public partial class AboutModal : UserControl
{
    public event EventHandler? CloseRequested;
    public event EventHandler? BackRequested;
    
    public AboutModal()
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
    
    private void OnNewsClick(object? sender, RoutedEventArgs e)
    {
        // TODO: Abrir página de novedades
        // Por ejemplo: Process.Start(new ProcessStartInfo("https://copyfy.app/news") { UseShellExecute = true });
        e.Handled = true;
    }
    
    private void OnGitHubClick(object? sender, RoutedEventArgs e)
    {
        // TODO: Abrir repositorio de GitHub
        // Por ejemplo: Process.Start(new ProcessStartInfo("https://github.com/copyfy/copyfy") { UseShellExecute = true });
        e.Handled = true;
    }
}

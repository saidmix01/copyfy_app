using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Copyfy.Models;

namespace Copyfy.Views;

public partial class FilterPanel : UserControl
{
    public event EventHandler<FilterType>? FilterChanged;
    public event EventHandler? CloseRequested;
    
    private FilterType _currentFilter = FilterType.Text;
    
    public FilterPanel()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
    
    private void OnCloseClick(object? sender, RoutedEventArgs e)
    {
        CloseRequested?.Invoke(this, EventArgs.Empty);
        e.Handled = true;
    }
    
    private void OnTextClick(object? sender, RoutedEventArgs e)
    {
        SetActiveFilter(FilterType.Text, raiseEvent: true);
    }
    
    private void OnImageClick(object? sender, RoutedEventArgs e)
    {
        SetActiveFilter(FilterType.Image, raiseEvent: true);
    }
    
    private void OnFavoritesClick(object? sender, RoutedEventArgs e)
    {
        SetActiveFilter(FilterType.Favorites, raiseEvent: true);
    }
    
    private void OnDocsClick(object? sender, RoutedEventArgs e)
    {
        SetActiveFilter(FilterType.Docs, raiseEvent: true);
    }
    
    /// <summary>
    /// Establece el filtro activo y actualiza el estado visual.
    /// </summary>
    /// <param name="filter">El filtro a activar.</param>
    /// <param name="raiseEvent">Si es true, dispara el evento FilterChanged.</param>
    public void SetActiveFilter(FilterType filter, bool raiseEvent = false)
    {
        _currentFilter = filter;
        
        // Reset all buttons
        ResetButton(TextButton);
        ResetButton(ImageButton);
        ResetButton(FavoritesButton);
        ResetButton(DocsButton);
        
        // Set active button
        Button? activeButton = filter switch
        {
            FilterType.Text => TextButton,
            FilterType.Image => ImageButton,
            FilterType.Favorites => FavoritesButton,
            FilterType.Docs => DocsButton,
            _ => null
        };
        
        if (activeButton != null)
        {
            activeButton.BorderBrush = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse("#4A9EFF"));
        }
        
        if (raiseEvent)
        {
            FilterChanged?.Invoke(this, filter);
        }
    }
    
    private void ResetButton(Button? button)
    {
        if (button != null)
        {
            button.BorderBrush = Avalonia.Media.Brushes.Transparent;
        }
    }
}

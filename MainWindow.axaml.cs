using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using Copyfy.ViewModels;
using Copyfy.Views;
using Copyfy.Models;

namespace Copyfy;

public partial class MainWindow : Window
{
    private MainWindowViewModel? _viewModel;
    
    public MainWindow()
    {
        InitializeComponent();
        _viewModel = new MainWindowViewModel();
        DataContext = _viewModel;
        SetupDragHandling();
        
        // Posicionar la ventana después de que esté cargada
        Opened += OnWindowOpened;
        Loaded += OnWindowLoaded;
    }
    
    private void OnWindowOpened(object? sender, EventArgs e)
    {
        PositionWindowToRight();
    }
    
    private void OnWindowLoaded(object? sender, RoutedEventArgs e)
    {
        // Asegurar posición y tamaño después de que todo esté cargado
        PositionWindowToRight();
        
        // Configurar el evento para guardar el SelectedIndex cuando cambia
        var listBox = this.FindControl<ListBox>("ItemsListBox");
        if (listBox != null)
        {
            listBox.SelectionChanged += OnListBoxSelectionChanged;
        }
        
        // El FilterPanel ahora usa DataBinding directamente con SelectedTab, no necesita suscripción manual
    }
    
    // Ya no necesitamos este método, el FilterPanel usa DataBinding directamente
    
    private void OnListBoxSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is ListBox listBox)
        {
            var viewModel = DataContext as ViewModels.MainWindowViewModel;
            if (viewModel != null && listBox.SelectedIndex >= 0)
            {
                // Actualizar el SelectedIndex en el ViewModel para que se guarde por tab
                viewModel.SelectedIndex = listBox.SelectedIndex;
            }
        }
    }
    
    private void PositionWindowToRight()
    {
        // Obtener la pantalla principal
        var screen = Screens.Primary ?? Screens.All.FirstOrDefault();
        if (screen == null) return;
        
        var workingArea = screen.WorkingArea;
        
        // Ocupar todo el alto de la pantalla
        Height = workingArea.Height;
        
        // Posicionar totalmente pegado a la derecha (sin margen)
        var x = workingArea.Width - Width;
        var y = 0;
        
        Position = new PixelPoint((int)x, (int)y);
        
        // Forzar actualización del tamaño
        InvalidateArrange();
        InvalidateMeasure();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private void SetupDragHandling()
    {
        if (TitleBar != null)
        {
            TitleBar.PointerPressed += (sender, e) =>
            {
                if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
                {
                    BeginMoveDrag(e);
                }
            };
        }
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }

    private void OnSettingsClick(object? sender, RoutedEventArgs e)
    {
        ShowSettingsModal();
        e.Handled = true;
    }
    
    private void ShowSettingsModal()
    {
        // Buscar el overlay después de que la ventana esté cargada
        var overlay = this.FindControl<Border>("ModalOverlay");
        var modal = this.FindControl<Views.SettingsModal>("SettingsModal");
        
        if (overlay != null)
        {
            // Conectar evento de cierre del modal
            if (modal != null)
            {
                modal.CloseRequested += (s, e) => HideSettingsModal();
            }
            
            overlay.IsVisible = true;
            overlay.ZIndex = 100;
            overlay.InvalidateVisual();
            overlay.InvalidateArrange();
        }
    }
    
    private void HideSettingsModal()
    {
        var overlay = this.FindControl<Border>("ModalOverlay");
        if (overlay != null)
        {
            overlay.IsVisible = false;
        }
    }
    
    private void OnModalOverlayClick(object? sender, PointerPressedEventArgs e)
    {
        // Cerrar modal al hacer clic en el overlay
        HideSettingsModal();
        e.Handled = true;
    }
    
    private void OnModalContentClick(object? sender, PointerPressedEventArgs e)
    {
        // Prevenir que el clic se propague al overlay
        e.Handled = true;
    }
    
    private void OnLoginClick(object? sender, RoutedEventArgs e)
    {
        ShowLoginModal();
        e.Handled = true;
    }
    
    private void ShowLoginModal()
    {
        var overlay = this.FindControl<Border>("LoginModalOverlay");
        var modal = this.FindControl<Views.LoginModal>("LoginModal");
        
        if (overlay != null)
        {
            // Conectar eventos del modal
            if (modal != null)
            {
                modal.CloseRequested += (s, e) => HideLoginModal();
                modal.LoginRequested += OnLoginRequested;
            }
            
            overlay.IsVisible = true;
            overlay.ZIndex = 100;
            overlay.InvalidateVisual();
            overlay.InvalidateArrange();
        }
    }
    
    private void HideLoginModal()
    {
        var overlay = this.FindControl<Border>("LoginModalOverlay");
        if (overlay != null)
        {
            overlay.IsVisible = false;
        }
    }
    
    private void OnLoginRequested(object? sender, (string Email, string Password) credentials)
    {
        // TODO: Implementar lógica de login
        HideLoginModal();
    }
    
    private void OnLoginModalOverlayClick(object? sender, PointerPressedEventArgs e)
    {
        HideLoginModal();
        e.Handled = true;
    }
    
    private void OnLoginModalContentClick(object? sender, PointerPressedEventArgs e)
    {
        e.Handled = true;
    }
    
    private void OnRegisterClick(object? sender, RoutedEventArgs e)
    {
        ShowRegisterModal();
        e.Handled = true;
    }
    
    private void ShowRegisterModal()
    {
        var overlay = this.FindControl<Border>("RegisterModalOverlay");
        var modal = this.FindControl<Views.RegisterModal>("RegisterModal");
        
        if (overlay != null)
        {
            // Conectar eventos del modal
            if (modal != null)
            {
                modal.CloseRequested += (s, e) => HideRegisterModal();
                modal.RegisterRequested += OnRegisterRequested;
            }
            
            overlay.IsVisible = true;
            overlay.ZIndex = 100;
            overlay.InvalidateVisual();
            overlay.InvalidateArrange();
        }
    }
    
    private void HideRegisterModal()
    {
        var overlay = this.FindControl<Border>("RegisterModalOverlay");
        if (overlay != null)
        {
            overlay.IsVisible = false;
        }
    }
    
    private void OnRegisterRequested(object? sender, (string Name, string Email, string Password) data)
    {
        // TODO: Implementar lógica de registro
        HideRegisterModal();
    }
    
    private void OnRegisterModalOverlayClick(object? sender, PointerPressedEventArgs e)
    {
        HideRegisterModal();
        e.Handled = true;
    }
    
    private void OnRegisterModalContentClick(object? sender, PointerPressedEventArgs e)
    {
        e.Handled = true;
    }
    
    private void OnFilterClick(object? sender, RoutedEventArgs e)
    {
        ToggleFilterPanel();
        e.Handled = true;
    }
    
    private void ToggleFilterPanel()
    {
        var overlay = this.FindControl<Border>("FilterPanelOverlay");
        var filterPanel = this.FindControl<Views.FilterPanel>("FilterPanel");
        
        if (overlay != null)
        {
            overlay.IsVisible = !overlay.IsVisible;
            
            if (overlay.IsVisible && filterPanel != null)
            {
                filterPanel.FilterChanged += OnFilterChanged;
                
                // Sincronizar el estado visual del FilterPanel con el filtro actual del ViewModel
                var viewModel = DataContext as ViewModels.MainWindowViewModel;
                if (viewModel != null)
                {
                    // Usar FilterType.Text por defecto (se actualizará cuando cambie el filtro)
                    filterPanel.SetActiveFilter(FilterType.Text, raiseEvent: false);
                }
            }
        }
    }
    
    private void HideFilterPanel()
    {
        var overlay = this.FindControl<Border>("FilterPanelOverlay");
        if (overlay != null)
        {
            overlay.IsVisible = false;
        }
    }
    
    private void OnFilterChanged(object? sender, FilterType filterType)
    {
        var viewModel = DataContext as ViewModels.MainWindowViewModel;
        if (viewModel != null)
        {
            viewModel.SetFilter(filterType);
            // El estado visual se actualiza automáticamente mediante DataBinding con SelectedTab
        }
        HideFilterPanel();
    }
    
    private void OnFilterPanelOverlayClick(object? sender, PointerPressedEventArgs e)
    {
        // Cerrar panel al hacer clic fuera
        HideFilterPanel();
        e.Handled = true;
    }
    
    private void OnFilterPanelClick(object? sender, PointerPressedEventArgs e)
    {
        // Prevenir que se cierre al hacer clic dentro del panel
        e.Handled = true;
    }
    
    private void OnToggleFavoriteClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button)
        {
            // En un DataTemplate, el DataContext del Button es el item
            var item = button.DataContext as ViewModels.ClipboardItemViewModel;
            if (item != null)
            {
                var viewModel = DataContext as ViewModels.MainWindowViewModel;
                viewModel?.ToggleFavorite(item.Id);
            }
        }
        e.Handled = true;
    }
    
    private void OnDeleteItemClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button)
        {
            // En un DataTemplate, el DataContext del Button es el item
            var item = button.DataContext as ViewModels.ClipboardItemViewModel;
            if (item != null)
            {
                var viewModel = DataContext as ViewModels.MainWindowViewModel;
                viewModel?.DeleteItem(item.Id);
            }
        }
        e.Handled = true;
    }
}

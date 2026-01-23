using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using Avalonia.Threading;
using Copyfy.ViewModels;
using Copyfy.Views;
using Copyfy.Models;

namespace Copyfy;

public partial class MainWindow : Window
{
    private MainWindowViewModel? _viewModel;
    private Views.TextViewerWindow? _textViewerWindow;
    
    public MainWindow()
    {
        InitializeComponent();
        _viewModel = new MainWindowViewModel();
        DataContext = _viewModel;
        SetupDragHandling();
        
        // Configurar ventana para que siempre esté en primer plano
        Topmost = true;
        
        // Evitar que se oculte al perder el foco
        Deactivated += OnWindowDeactivated;
        LostFocus += OnWindowLostFocus;
        
        // Posicionar la ventana después de que esté cargada
        Opened += OnWindowOpened;
        Loaded += OnWindowLoaded;
    }
    
    private void OnWindowDeactivated(object? sender, EventArgs e)
    {
        // Mantener la ventana visible y en primer plano incluso al perder el foco
        // Solo si la ventana está visible (no oculta)
        if (IsVisible)
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (IsVisible)
                {
                    Topmost = true;
                    // No activar automáticamente para evitar interrumpir al usuario
                    // Solo mantener en primer plano
                }
            });
        }
    }
    
    private void OnWindowLostFocus(object? sender, RoutedEventArgs e)
    {
        // Mantener la ventana visible y en primer plano incluso al perder el foco
        if (IsVisible)
        {
            Topmost = true;
        }
    }
    
    private void OnWindowOpened(object? sender, EventArgs e)
    {
        PositionWindowToRight();
        // Asegurar que esté en primer plano cuando se abre
        Topmost = true;
        Activate();
    }
    
    private void OnWindowLoaded(object? sender, RoutedEventArgs e)
    {
        // Asegurar posición y tamaño después de que todo esté cargado
        PositionWindowToRight();
        
        // Asegurar que esté en primer plano cuando se carga
        Topmost = true;
        Activate();
        
        // Configurar el evento para guardar el SelectedIndex cuando cambia
        var listBox = this.FindControl<ListBox>("ItemsListBox");
        if (listBox != null)
        {
            listBox.SelectionChanged += OnListBoxSelectionChanged;
            // Configurar manejo de tecla Enter
            listBox.KeyDown += OnListBoxKeyDown;
        }
        
        // Establecer la referencia a la ventana principal en el servicio de pegado
        if (_viewModel != null)
        {
            _viewModel.SetMainWindow(this);
            
            // Obtener el TrayIcon del SystemTrayService y pasarlo al PasteService
            // Esperar un poco para que el SystemTrayService se inicialice completamente
            Dispatcher.UIThread.Post(async () =>
            {
                await Task.Delay(500); // Esperar 500ms para que el tray se inicialice
                
                if (Application.Current is App appInstance)
                {
                    var systemTrayService = appInstance.GetSystemTrayService();
                    if (systemTrayService != null)
                    {
                        var trayIcon = systemTrayService.GetTrayIcon();
                        _viewModel?.SetTrayIcon(trayIcon);
                    }
                }
            });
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
        // Ocultar en lugar de cerrar (el cierre real se maneja en App.axaml.cs)
        Hide();
        e.Handled = true;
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
                filterPanel.CloseRequested += OnFilterPanelCloseRequested;
                
                // Sincronizar el estado visual del FilterPanel con el filtro actual del ViewModel
                var viewModel = DataContext as ViewModels.MainWindowViewModel;
                if (viewModel != null)
                {
                    // Sincronizar con el filtro actual del ViewModel
                    filterPanel.SetActiveFilter(viewModel.SelectedTab, raiseEvent: false);
                }
            }
            else if (filterPanel != null)
            {
                // Limpiar eventos cuando se oculta
                filterPanel.FilterChanged -= OnFilterChanged;
                filterPanel.CloseRequested -= OnFilterPanelCloseRequested;
            }
        }
    }
    
    private void OnFilterPanelCloseRequested(object? sender, EventArgs e)
    {
        HideFilterPanel();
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
    
    private void OnViewTextClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button)
        {
            // En un DataTemplate, el DataContext del Button es el item
            var item = button.DataContext as ViewModels.ClipboardItemViewModel;
            if (item != null && item.Type == "text" && !string.IsNullOrEmpty(item.Content))
            {
                ShowTextViewerModal(item.Content);
            }
        }
        e.Handled = true;
    }
    
    private void OnItemClick(object? sender, PointerPressedEventArgs e)
    {
        System.Diagnostics.Debug.WriteLine("[MainWindow] OnItemClick llamado");
        Console.WriteLine("[MainWindow] OnItemClick llamado");
        
        // Solo procesar clic izquierdo
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            System.Diagnostics.Debug.WriteLine("[MainWindow] No es clic izquierdo, ignorando");
            return;
        }
        
        // Prevenir que se propague si se hace clic en un botón
        if (e.Source is Button)
        {
            System.Diagnostics.Debug.WriteLine("[MainWindow] Clic en botón, ignorando");
            return;
        }
        
        if (sender is Border border)
        {
            var item = border.DataContext as ViewModels.ClipboardItemViewModel;
            if (item != null)
            {
                System.Diagnostics.Debug.WriteLine($"[MainWindow] Item encontrado - Tipo: {item.Type}, ID: {item.Id}");
                Console.WriteLine($"[MainWindow] Item encontrado - Tipo: {item.Type}, ID: {item.Id}");
                
                // Ejecutar el comando de pegar
                if (item.PasteCommand.CanExecute(null))
                {
                    System.Diagnostics.Debug.WriteLine("[MainWindow] Ejecutando PasteCommand...");
                    Console.WriteLine("[MainWindow] Ejecutando PasteCommand...");
                    
                    // Ejecutar el comando (RelayCommand maneja async automáticamente)
                    try
                    {
                        item.PasteCommand.Execute(null);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[MainWindow] Excepción al ejecutar PasteCommand: {ex.Message}");
                        System.Diagnostics.Debug.WriteLine($"[MainWindow] StackTrace: {ex.StackTrace}");
                        Console.WriteLine($"[MainWindow] Excepción al ejecutar PasteCommand: {ex.Message}");
                        Console.WriteLine($"[MainWindow] StackTrace: {ex.StackTrace}");
                    }
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("[MainWindow] PasteCommand no puede ejecutarse (CanExecute = false)");
                    Console.WriteLine("[MainWindow] PasteCommand no puede ejecutarse (CanExecute = false)");
                }
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("[MainWindow] Item es null");
                Console.WriteLine("[MainWindow] Item es null");
            }
        }
        else
        {
            System.Diagnostics.Debug.WriteLine($"[MainWindow] Sender no es Border, es: {sender?.GetType().Name ?? "null"}");
            Console.WriteLine($"[MainWindow] Sender no es Border, es: {sender?.GetType().Name ?? "null"}");
        }
        
        e.Handled = true;
    }
    
    private void OnListBoxKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            if (sender is ListBox listBox && listBox.SelectedItem is ViewModels.ClipboardItemViewModel item)
            {
                // Ejecutar el comando de pegar
                if (item.PasteCommand.CanExecute(null))
                {
                    item.PasteCommand.Execute(null);
                }
                e.Handled = true;
            }
        }
    }
    
    private void ShowTextViewerModal(string text)
    {
        // Si ya hay una ventana abierta, cerrarla primero
        if (_textViewerWindow != null && _textViewerWindow.IsVisible)
        {
            _textViewerWindow.Close();
            _textViewerWindow = null;
        }
        
        // Crear nueva ventana
        _textViewerWindow = new Views.TextViewerWindow();
        
        // Establecer el texto después de crear la ventana
        _textViewerWindow.TextContent = text;
        
        // Suscribirse al evento de cierre para limpiar la referencia
        _textViewerWindow.Closed += (s, e) =>
        {
            _textViewerWindow = null;
        };
        
        // Mostrar la ventana
        _textViewerWindow.Show();
        _textViewerWindow.Activate();
        
        // Asegurar que el texto se establezca después de mostrar usando un pequeño delay
        // para garantizar que el TextEditor esté completamente inicializado
        Dispatcher.UIThread.Post(() =>
        {
            if (_textViewerWindow != null)
            {
                _textViewerWindow.TextContent = text;
            }
        }, DispatcherPriority.Loaded);
    }
}

using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Copyfy.Repositories;
using Copyfy.Services;

namespace Copyfy;

public partial class App : Application
{
    private SystemTrayService? _systemTrayService;
    private GlobalHotkeyService? _globalHotkeyService;
    private MainWindow? _mainWindow;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Crear ventana principal
            _mainWindow = new MainWindow();
            desktop.MainWindow = _mainWindow;

            // Inicializar servicios
            InitializeServices();

            // Configurar comportamiento de cierre de ventana (ocultar en lugar de cerrar)
            _mainWindow.Closing += OnMainWindowClosing;

            // Limpiar recursos cuando la aplicación se cierre
            desktop.Exit += (s, e) =>
            {
                _systemTrayService?.Dispose();
                _globalHotkeyService?.Dispose();
            };

            // Verificar si debe iniciar minimizada
            CheckStartMinimized();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void InitializeServices()
    {
        if (_mainWindow == null)
            return;

        // Inicializar System Tray
        _systemTrayService = new SystemTrayService();
        _systemTrayService.Initialize("/media/icon/icon.png", "Copyfy++");
        _systemTrayService.ToggleWindowRequested += OnToggleWindowRequested;
        _systemTrayService.ExitRequested += OnExitRequested;

        // Inicializar Global Hotkey
        _globalHotkeyService = new GlobalHotkeyService();
        _globalHotkeyService.RegisterAltX();
        _globalHotkeyService.HotkeyPressed += OnHotkeyPressed;

        // Actualizar estado inicial del menú del tray
        UpdateTrayMenuText();
    }

    private void CheckStartMinimized()
    {
        if (_mainWindow == null)
            return;

        try
        {
            var dbService = new DatabaseService();
            var settingsRepo = new SettingsRepository(dbService);
            var settings = settingsRepo.GetSettings();

            if (settings.StartMinimized)
            {
                // Ocultar ventana al inicio
                Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                {
                    _mainWindow?.Hide();
                    UpdateTrayMenuText();
                });
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[App] Error verificando StartMinimized: {ex.Message}");
            Console.WriteLine($"[App] Error verificando StartMinimized: {ex.Message}");
        }
    }

    private void OnMainWindowClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        // Cancelar el cierre real y solo ocultar la ventana
        e.Cancel = true;
        
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            _mainWindow?.Hide();
            UpdateTrayMenuText();
        });
    }

    private void OnToggleWindowRequested(object? sender, EventArgs e)
    {
        ToggleWindow();
    }

    private void OnHotkeyPressed(object? sender, EventArgs e)
    {
        // El evento viene de un hilo de background, usar Dispatcher
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            ToggleWindow();
        });
    }

    private bool _isToggling = false;
    private DateTime _lastToggleTime = DateTime.MinValue;
    private const int ToggleDebounceMs = 200; // 200ms de debounce

    private void ToggleWindow()
    {
        if (_mainWindow == null)
            return;

        // Prevenir múltiples toggles simultáneos con debounce
        var now = DateTime.Now;
        if (_isToggling || (now - _lastToggleTime).TotalMilliseconds < ToggleDebounceMs)
            return;

        _isToggling = true;
        _lastToggleTime = now;

        try
        {
            if (_mainWindow.IsVisible)
            {
                _mainWindow.Hide();
            }
            else
            {
                _mainWindow.Show();
                _mainWindow.Activate();
                // Mantener siempre en primer plano
                _mainWindow.Topmost = true;
            }

            UpdateTrayMenuText();
        }
        finally
        {
            // Resetear el flag después de un pequeño delay
            System.Threading.Tasks.Task.Delay(ToggleDebounceMs).ContinueWith(_ =>
            {
                Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                {
                    _isToggling = false;
                });
            });
        }
    }

    private void UpdateTrayMenuText()
    {
        if (_systemTrayService != null && _mainWindow != null)
        {
            _systemTrayService.UpdateMenuText(_mainWindow.IsVisible);
        }
    }

    /// <summary>
    /// Obtiene el servicio de System Tray para uso externo.
    /// </summary>
    public SystemTrayService? GetSystemTrayService()
    {
        return _systemTrayService;
    }

    private void OnExitRequested(object? sender, EventArgs e)
    {
        // Cerrar la aplicación completamente
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            // Limpiar recursos antes de cerrar
            _systemTrayService?.Dispose();
            _globalHotkeyService?.Dispose();
            
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                desktop.Shutdown();
            }
        });
    }
}

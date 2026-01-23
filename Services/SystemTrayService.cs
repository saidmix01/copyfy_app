using System;
using Avalonia.Controls;
using Avalonia.Controls.Platform;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.Media.Imaging;

namespace Copyfy.Services;

/// <summary>
/// Servicio para gestionar el icono en la bandeja del sistema (system tray).
/// Multiplataforma: Windows, Linux, macOS.
/// </summary>
public class SystemTrayService : IDisposable
{
    private TrayIcon? _trayIcon;
    private bool _disposed = false;

    /// <summary>
    /// Evento que se dispara cuando se solicita mostrar/ocultar la ventana desde el tray.
    /// </summary>
    public event EventHandler? ToggleWindowRequested;

    /// <summary>
    /// Evento que se dispara cuando se solicita salir de la aplicación desde el tray.
    /// </summary>
    public event EventHandler? ExitRequested;

    /// <summary>
    /// Inicializa el icono de la bandeja del sistema.
    /// </summary>
    /// <param name="iconPath">Ruta al icono (asset de Avalonia, ej: "/media/icon/icon.png")</param>
    /// <param name="tooltip">Texto del tooltip del icono</param>
    public void Initialize(string iconPath, string tooltip = "Copyfy++")
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(SystemTrayService));

        Dispatcher.UIThread.Post(() =>
        {
            try
            {
                // Cargar el icono desde assets de Avalonia
                // Intentar múltiples formatos y rutas
                WindowIcon? icon = null;
                var iconPaths = new[]
                {
                    "/media/icon/icon.ico",                 // Ruta relativa .ico (preferido para system tray)
                    "/media/icon/icon.png",                 // Ruta relativa .png
                    "avares://Copyfy/media/icon/icon.ico",  // Formato avares .ico
                    "avares://Copyfy/media/icon/icon.png",  // Formato avares .png
                    iconPath                                 // Ruta proporcionada como fallback
                };

                foreach (var path in iconPaths)
                {
                    try
                    {
                        Uri uri;
                        if (path.StartsWith("avares://"))
                        {
                            uri = new Uri(path);
                        }
                        else if (path.StartsWith("/"))
                        {
                            // Ruta relativa de asset
                            uri = new Uri(path, UriKind.Relative);
                        }
                        else
                        {
                            // Intentar como ruta relativa primero
                            uri = new Uri(path, UriKind.Relative);
                        }

                        var stream = AssetLoader.Open(uri);
                        icon = new WindowIcon(stream);
                        System.Diagnostics.Debug.WriteLine($"[SystemTrayService] Icono cargado exitosamente desde: {path}");
                        break;
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[SystemTrayService] No se pudo cargar desde {path}: {ex.Message}");
                        continue;
                    }
                }

                // Crear TrayIcon (funcionará incluso sin icono en algunas plataformas)
                _trayIcon = new TrayIcon
                {
                    ToolTipText = tooltip
                };

                if (icon != null)
                {
                    _trayIcon.Icon = icon;
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("[SystemTrayService] Advertencia: No se pudo cargar el icono, pero el TrayIcon se creará sin icono");
                    Console.WriteLine("[SystemTrayService] Advertencia: No se pudo cargar el icono, pero el TrayIcon se creará sin icono");
                }

                // Crear menú contextual
                var contextMenu = new NativeMenu();
                
                var showHideItem = new NativeMenuItem("Mostrar / Ocultar");
                showHideItem.Click += (s, e) => ToggleWindowRequested?.Invoke(this, EventArgs.Empty);
                contextMenu.Add(showHideItem);

                contextMenu.Add(new NativeMenuItemSeparator());

                var exitItem = new NativeMenuItem("Salir");
                exitItem.Click += (s, e) => ExitRequested?.Invoke(this, EventArgs.Empty);
                contextMenu.Add(exitItem);

                _trayIcon.Menu = contextMenu;

                // Evento de clic en el icono (alternativa para mostrar/ocultar)
                _trayIcon.Clicked += (s, e) => ToggleWindowRequested?.Invoke(this, EventArgs.Empty);

                _trayIcon.IsVisible = true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[SystemTrayService] Error inicializando tray icon: {ex.Message}");
                Console.WriteLine($"[SystemTrayService] Error inicializando tray icon: {ex.Message}");
            }
        });
    }

    /// <summary>
    /// Actualiza el texto del tooltip del icono.
    /// </summary>
    public void UpdateTooltip(string tooltip)
    {
        if (_disposed || _trayIcon == null)
            return;

        Dispatcher.UIThread.Post(() =>
        {
            if (_trayIcon != null)
            {
                _trayIcon.ToolTipText = tooltip;
            }
        });
    }

    /// <summary>
    /// Actualiza el texto del menú "Mostrar / Ocultar" según el estado de la ventana.
    /// </summary>
    public void UpdateMenuText(bool isWindowVisible)
    {
        if (_disposed || _trayIcon?.Menu == null)
            return;

        Dispatcher.UIThread.Post(() =>
        {
            if (_trayIcon?.Menu?.Items?.Count > 0)
            {
                var showHideItem = _trayIcon.Menu.Items[0] as NativeMenuItem;
                if (showHideItem != null)
                {
                    showHideItem.Header = isWindowVisible ? "Ocultar" : "Mostrar";
                }
            }
        });
    }

    /// <summary>
    /// Obtiene la referencia al TrayIcon para uso externo (ej: notificaciones).
    /// </summary>
    public TrayIcon? GetTrayIcon()
    {
        return _trayIcon;
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        Dispatcher.UIThread.Post(() =>
        {
            if (_trayIcon != null)
            {
                _trayIcon.IsVisible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
        });

        _disposed = true;
    }
}

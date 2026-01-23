using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Platform;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Copyfy.Models;
using Copyfy.ViewModels;
using TextCopy;

namespace Copyfy.Services;

/// <summary>
/// Servicio para pegar contenido del portapapeles de Copyfy hacia la aplicación activa del sistema.
/// Multiplataforma: Windows, Linux, macOS.
/// </summary>
public class PasteService
{
    private Window? _mainWindow;
    private TrayIcon? _trayIcon;
    private bool _isWayland = false;
    private bool _waylandChecked = false;

    public PasteService()
    {
    }

    /// <summary>
    /// Establece la referencia a la ventana principal para poder ocultarla.
    /// </summary>
    public void SetMainWindow(Window mainWindow)
    {
        _mainWindow = mainWindow;
        CheckWayland();
    }

    /// <summary>
    /// Establece la referencia al TrayIcon para mostrar notificaciones.
    /// </summary>
    public void SetTrayIcon(TrayIcon? trayIcon)
    {
        _trayIcon = trayIcon;
    }

    /// <summary>
    /// Detecta si el sistema está ejecutándose en Wayland.
    /// </summary>
    private void CheckWayland()
    {
        if (_waylandChecked)
            return;

        _waylandChecked = true;

        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            _isWayland = false;
            return;
        }

        try
        {
            // Verificar la variable de entorno WAYLAND_DISPLAY
            var waylandDisplay = Environment.GetEnvironmentVariable("WAYLAND_DISPLAY");
            var xdgSessionType = Environment.GetEnvironmentVariable("XDG_SESSION_TYPE");
            
            _isWayland = !string.IsNullOrEmpty(waylandDisplay) || 
                        (xdgSessionType?.Equals("wayland", StringComparison.OrdinalIgnoreCase) == true);

            System.Diagnostics.Debug.WriteLine($"[PasteService] Wayland detectado: {_isWayland}");
            Console.WriteLine($"[PasteService] Wayland detectado: {_isWayland}");
        }
        catch
        {
            _isWayland = false;
        }
    }

    /// <summary>
    /// Pega un item del portapapeles hacia la aplicación activa del sistema.
    /// 1. Escribe el contenido al clipboard del sistema
    /// 2. Oculta la ventana de Copyfy
    /// 3. Espera un delay mínimo
    /// 4. Simula Ctrl+V (Windows/Linux) o Cmd+V (macOS)
    /// </summary>
    public async Task PasteClipboardItemAsync(ClipboardItemViewModel item)
    {
        System.Diagnostics.Debug.WriteLine($"[PasteService] PasteClipboardItemAsync iniciado - Tipo: {item.Type}, ID: {item.Id}");
        Console.WriteLine($"[PasteService] PasteClipboardItemAsync iniciado - Tipo: {item.Type}, ID: {item.Id}");
        
        try
        {
            // 1. Escribir contenido al clipboard del sistema
            if (item.Type == "text")
            {
                var content = item.Content ?? string.Empty;
                System.Diagnostics.Debug.WriteLine($"[PasteService] Escribiendo texto al clipboard: {content.Length} caracteres");
                Console.WriteLine($"[PasteService] Escribiendo texto al clipboard: {content.Length} caracteres");
                await WriteTextToClipboardAsync(content!); // content nunca será null aquí por el ?? string.Empty
            }
            else if (item.Type == "image")
            {
                System.Diagnostics.Debug.WriteLine("[PasteService] Escribiendo imagen al clipboard");
                Console.WriteLine("[PasteService] Escribiendo imagen al clipboard");
                await WriteImageToClipboardAsync(item);
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"[PasteService] Tipo de item no soportado: {item.Type}");
                Console.WriteLine($"[PasteService] Tipo de item no soportado: {item.Type}");
                return;
            }

            System.Diagnostics.Debug.WriteLine("[PasteService] Contenido escrito al clipboard, ocultando ventana...");
            Console.WriteLine("[PasteService] Contenido escrito al clipboard, ocultando ventana...");

            // 2. Ocultar la ventana de Copyfy (desde UI thread)
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                if (_mainWindow != null)
                {
                    System.Diagnostics.Debug.WriteLine("[PasteService] Ocultando ventana principal");
                    Console.WriteLine("[PasteService] Ocultando ventana principal");
                    _mainWindow.Hide();
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("[PasteService] WARNING: _mainWindow es null!");
                    Console.WriteLine("[PasteService] WARNING: _mainWindow es null!");
                }
            });

            // 3. Esperar un delay mínimo para que la ventana se oculte y el foco vuelva a la app anterior
            // Aumentamos el delay a 80ms para dar más tiempo a que el sistema operativo restaure el foco
            System.Diagnostics.Debug.WriteLine("[PasteService] Esperando 80ms antes de simular pegado...");
            Console.WriteLine("[PasteService] Esperando 80ms antes de simular pegado...");
            await Task.Delay(80);

            // 4. Simular el atajo de pegar según el OS (en background thread)
            // En Wayland, no podemos simular teclas fácilmente, así que mostramos notificación
            if (_isWayland)
            {
                System.Diagnostics.Debug.WriteLine("[PasteService] Wayland detectado, mostrando notificación en lugar de simular pegado");
                Console.WriteLine("[PasteService] Wayland detectado, mostrando notificación en lugar de simular pegado");
                await ShowNotificationAsync("Contenido copiado", "Presiona Ctrl+V para pegar");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("[PasteService] Simulando atajo de pegar...");
                Console.WriteLine("[PasteService] Simulando atajo de pegar...");
                bool pasteSimulated = await Task.Run(async () =>
                {
                    return await SimulatePasteAsync();
                });

                // Si la simulación falló, mostrar notificación
                if (!pasteSimulated)
                {
                    System.Diagnostics.Debug.WriteLine("[PasteService] Simulación de pegado falló, mostrando notificación");
                    Console.WriteLine("[PasteService] Simulación de pegado falló, mostrando notificación");
                    await ShowNotificationAsync("Contenido copiado", "Presiona Ctrl+V para pegar");
                }
            }
            
            System.Diagnostics.Debug.WriteLine("[PasteService] PasteClipboardItemAsync completado exitosamente");
            Console.WriteLine("[PasteService] PasteClipboardItemAsync completado exitosamente");
        }
        catch (Exception ex)
        {
            // Manejar errores silenciosamente (no crashear la app)
            System.Diagnostics.Debug.WriteLine($"[PasteService] Error al pegar: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"[PasteService] StackTrace: {ex.StackTrace}");
            Console.WriteLine($"[PasteService] Error al pegar: {ex.Message}");
            Console.WriteLine($"[PasteService] StackTrace: {ex.StackTrace}");
        }
    }

    /// <summary>
    /// Escribe texto al clipboard del sistema.
    /// En Wayland o si TextCopy falla, usa el clipboard de Avalonia.
    /// </summary>
    private async Task WriteTextToClipboardAsync(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        // En Wayland, usar directamente el clipboard de Avalonia
        if (_isWayland)
        {
            await WriteTextToAvaloniaClipboardAsync(text);
            return;
        }

        // Intentar usar TextCopy primero
        try
        {
            await Task.Run(() => ClipboardService.SetText(text));
            System.Diagnostics.Debug.WriteLine($"[PasteService] Texto escrito al clipboard con TextCopy: {text.Length} caracteres");
            return;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PasteService] TextCopy falló: {ex.Message}, usando Avalonia clipboard");
            Console.WriteLine($"[PasteService] TextCopy falló: {ex.Message}, usando Avalonia clipboard");
        }

        // Si TextCopy falla, usar Avalonia clipboard como fallback
        await WriteTextToAvaloniaClipboardAsync(text);
    }

    /// <summary>
    /// Escribe texto al clipboard usando el clipboard de Avalonia.
    /// </summary>
    private async Task WriteTextToAvaloniaClipboardAsync(string text)
    {
        try
        {
            var app = Application.Current;
            if (app?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
            {
                System.Diagnostics.Debug.WriteLine("[PasteService] No se pudo obtener el ApplicationLifetime para clipboard");
                return;
            }

            var clipboard = desktop.MainWindow?.Clipboard;
            if (clipboard == null)
            {
                System.Diagnostics.Debug.WriteLine("[PasteService] No se pudo obtener el clipboard de Avalonia");
                return;
            }

            await clipboard.SetTextAsync(text);
            System.Diagnostics.Debug.WriteLine($"[PasteService] Texto escrito al clipboard con Avalonia: {text.Length} caracteres");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PasteService] Error escribiendo texto con Avalonia clipboard: {ex.Message}");
            Console.WriteLine($"[PasteService] Error escribiendo texto con Avalonia clipboard: {ex.Message}");
            throw;
        }
    }

    /// <summary>
    /// Escribe una imagen al clipboard del sistema usando Avalonia clipboard.
    /// </summary>
    private async Task WriteImageToClipboardAsync(ClipboardItemViewModel item)
    {
        try
        {
            // Obtener el clipboard de Avalonia
            var app = Application.Current;
            if (app?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
            {
                System.Diagnostics.Debug.WriteLine("[PasteService] No se pudo obtener el ApplicationLifetime");
                return;
            }

            var clipboard = desktop.MainWindow?.Clipboard;
            if (clipboard == null)
            {
                System.Diagnostics.Debug.WriteLine("[PasteService] No se pudo obtener el clipboard");
                return;
            }

            Bitmap? bitmap = null;

            // Intentar cargar desde Base64 primero
            if (!string.IsNullOrEmpty(item.ImageBase64))
            {
                try
                {
                    var imageBytes = Convert.FromBase64String(item.ImageBase64);
                    using var stream = new MemoryStream(imageBytes);
                    bitmap = new Bitmap(stream);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[PasteService] Error decodificando Base64: {ex.Message}");
                }
            }

            // Si no se pudo cargar desde Base64, intentar desde archivo
            if (bitmap == null && !string.IsNullOrEmpty(item.ImagePath))
            {
                try
                {
                    var imageService = new ImageService();
                    var imageBytes = await imageService.GetImageBytes(new ClipboardItem
                    {
                        Id = item.Id,
                        Type = "image",
                        ImagePath = item.ImagePath,
                        ImageBase64 = item.ImageBase64
                    });

                    if (imageBytes != null)
                    {
                        using var stream = new MemoryStream(imageBytes);
                        bitmap = new Bitmap(stream);
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[PasteService] Error cargando imagen desde archivo: {ex.Message}");
                }
            }

            if (bitmap == null)
            {
                System.Diagnostics.Debug.WriteLine("[PasteService] No se pudo cargar la imagen");
                return;
            }

            // Escribir la imagen al clipboard usando DataObject
            // En Avalonia, las imágenes se escriben usando formatos específicos como "image/png" o "PNG"
            var dataObject = new DataObject();
            
            // Intentar establecer la imagen usando diferentes formatos según la plataforma
            // Formato estándar: "image/png" para PNG
            bool imageSet = false;
            try
            {
                // Primero intentar con formato MIME estándar
                dataObject.Set("image/png", bitmap);
                imageSet = true;
            }
            catch
            {
                // Si falla, intentar con formato genérico de imagen
                try
                {
                    dataObject.Set("PNG", bitmap);
                    imageSet = true;
                }
                catch
                {
                    // Último intento con otros formatos comunes
                    try
                    {
                        dataObject.Set("image/jpeg", bitmap);
                        imageSet = true;
                    }
                    catch
                    {
                        try
                        {
                            dataObject.Set("JPEG", bitmap);
                            imageSet = true;
                        }
                        catch
                        {
                            System.Diagnostics.Debug.WriteLine("[PasteService] No se pudo establecer ningún formato de imagen");
                            return;
                        }
                    }
                }
            }
            
            if (imageSet)
            {
                await clipboard.SetDataObjectAsync(dataObject);
            }
            
            System.Diagnostics.Debug.WriteLine("[PasteService] Imagen escrita al clipboard");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PasteService] Error escribiendo imagen al clipboard: {ex.Message}");
        }
    }

    /// <summary>
    /// Simula el atajo de pegar según el sistema operativo.
    /// Windows/Linux: Ctrl + V
    /// macOS: Cmd + V
    /// 
    /// NOTA: SharpHook no tiene Simulator para simular teclas, solo para capturarlas.
    /// Usamos procesos del sistema como alternativa multiplataforma.
    /// 
    /// Retorna true si la simulación fue exitosa, false en caso contrario.
    /// </summary>
    private async Task<bool> SimulatePasteAsync()
    {
        try
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            {
                // macOS: Cmd + V usando AppleScript
                var processStartInfo = new ProcessStartInfo
                {
                    FileName = "osascript",
                    Arguments = "-e 'tell application \"System Events\" to keystroke \"v\" using command down'",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                
                using var process = Process.Start(processStartInfo);
                if (process != null)
                {
                    await process.WaitForExitAsync();
                    bool success = process.ExitCode == 0;
                    System.Diagnostics.Debug.WriteLine($"[PasteService] macOS paste simulation: {(success ? "success" : "failed")}");
                    return success;
                }
                return false;
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                // Linux: Ctrl + V usando xdotool (solo funciona en X11, no en Wayland)
                if (_isWayland)
                {
                    System.Diagnostics.Debug.WriteLine("[PasteService] Wayland detectado, no se puede usar xdotool");
                    return false;
                }

                var processStartInfo = new ProcessStartInfo
                {
                    FileName = "xdotool",
                    Arguments = "key ctrl+v",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                
                using var process = Process.Start(processStartInfo);
                if (process != null)
                {
                    await process.WaitForExitAsync();
                    bool success = process.ExitCode == 0;
                    System.Diagnostics.Debug.WriteLine($"[PasteService] Linux paste simulation: {(success ? "success" : "failed")}");
                    return success;
                }
                return false;
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                // Windows: Ctrl + V usando P/Invoke a user32.dll
                WindowsNativeMethods.SimulateCtrlV();
                System.Diagnostics.Debug.WriteLine("[PasteService] Windows paste simulation: success");
                return true;
            }

            return false;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PasteService] Error simulando atajo de pegar: {ex.Message}");
            Console.WriteLine($"[PasteService] Error simulando atajo de pegar: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Muestra una notificación del sistema al usuario.
    /// En Linux/Wayland usa notify-send, en otros sistemas usa el TrayIcon.
    /// </summary>
    private async Task ShowNotificationAsync(string title, string message)
    {
        try
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                // En Linux, usar notify-send para notificaciones del sistema
                await Task.Run(() =>
                {
                    try
                    {
                        var processStartInfo = new ProcessStartInfo
                        {
                            FileName = "notify-send",
                            Arguments = $"--urgency=normal --expire-time=5000 \"{title}\" \"{message}\"",
                            UseShellExecute = false,
                            CreateNoWindow = true,
                            RedirectStandardOutput = true,
                            RedirectStandardError = true
                        };
                        
                        using var process = Process.Start(processStartInfo);
                        if (process != null)
                        {
                            process.WaitForExit();
                            System.Diagnostics.Debug.WriteLine($"[PasteService] Notificación del sistema enviada: {title} - {message}");
                            Console.WriteLine($"[PasteService] Notificación del sistema enviada: {title} - {message}");
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[PasteService] Error enviando notificación con notify-send: {ex.Message}");
                        Console.WriteLine($"[PasteService] Error enviando notificación con notify-send: {ex.Message}");
                        // Fallback a tooltip si notify-send no está disponible
                        ShowTooltipNotification(title, message);
                    }
                });
            }
            else
            {
                // En otros sistemas, usar tooltip del TrayIcon
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    ShowTooltipNotification(title, message);
                });
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PasteService] Error mostrando notificación: {ex.Message}");
            Console.WriteLine($"[PasteService] Error mostrando notificación: {ex.Message}");
        }
    }

    /// <summary>
    /// Muestra una notificación usando el tooltip del TrayIcon como fallback.
    /// </summary>
    private void ShowTooltipNotification(string title, string message)
    {
        try
        {
            if (_trayIcon != null)
            {
                // Actualizar el tooltip con el mensaje de notificación
                _trayIcon.ToolTipText = $"{title}: {message}";
                
                // Restaurar el tooltip después de 5 segundos
                Task.Delay(5000).ContinueWith(_ =>
                {
                    Dispatcher.UIThread.Post(() =>
                    {
                        if (_trayIcon != null)
                        {
                            _trayIcon.ToolTipText = "Copyfy++";
                        }
                    });
                });
            }
            else
            {
                // Si no hay TrayIcon, mostrar en consola
                System.Diagnostics.Debug.WriteLine($"[PasteService] NOTIFICACIÓN: {title} - {message}");
                Console.WriteLine($"[PasteService] NOTIFICACIÓN: {title} - {message}");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PasteService] Error mostrando tooltip: {ex.Message}");
        }
    }
}

// P/Invoke para Windows
internal static class WindowsNativeMethods
{
    [DllImport("user32.dll")]
    internal static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, int dwExtraInfo);

    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const byte VK_CONTROL = 0x11;
    private const byte VK_V = 0x56;

    internal static void SimulateCtrlV()
    {
        // Presionar Ctrl
        keybd_event(VK_CONTROL, 0, 0, 0);
        System.Threading.Thread.Sleep(20);
        // Presionar V
        keybd_event(VK_V, 0, 0, 0);
        System.Threading.Thread.Sleep(20);
        // Soltar V
        keybd_event(VK_V, 0, KEYEVENTF_KEYUP, 0);
        System.Threading.Thread.Sleep(20);
        // Soltar Ctrl
        keybd_event(VK_CONTROL, 0, KEYEVENTF_KEYUP, 0);
    }
}

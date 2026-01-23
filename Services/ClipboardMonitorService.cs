using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using System.IO;
using System.Text;
using System.Runtime.InteropServices;

namespace Copyfy.Services;

/// <summary>
/// Servicio para monitorear el portapapeles del sistema.
/// Detecta cambios en texto e imágenes y los guarda automáticamente.
/// </summary>
public class ClipboardMonitorService : IDisposable
{
    private readonly Func<string, Task>? _onTextCopied;
    private readonly Func<string, string, Task>? _onImageCopied;
    private CancellationTokenSource? _cancellationTokenSource;
    private Task? _monitoringTask;
    private string _lastTextHash = string.Empty;
    private string _lastImageHash = string.Empty;
    private bool _isMonitoring = false;
    private bool _disposed = false;

    public ClipboardMonitorService(
        Func<string, Task>? onTextCopied = null,
        Func<string, string, Task>? onImageCopied = null)
    {
        _onTextCopied = onTextCopied;
        _onImageCopied = onImageCopied;
    }

    /// <summary>
    /// Inicia el monitoreo del portapapeles.
    /// </summary>
    public void StartMonitoring()
    {
        if (_isMonitoring)
        {
            System.Diagnostics.Debug.WriteLine("[ClipboardMonitor] Already monitoring");
            Console.WriteLine("[ClipboardMonitor] Already monitoring");
            return;
        }

        _isMonitoring = true;
        _cancellationTokenSource = new CancellationTokenSource();
        _monitoringTask = Task.Run(async () => await MonitorClipboardAsync(_cancellationTokenSource.Token));
        
        System.Diagnostics.Debug.WriteLine("[ClipboardMonitor] Monitoring started");
        Console.WriteLine("[ClipboardMonitor] Monitoring started");
    }

    /// <summary>
    /// Detiene el monitoreo del portapapeles.
    /// </summary>
    public void StopMonitoring()
    {
        if (!_isMonitoring) return;

        _isMonitoring = false;
        _cancellationTokenSource?.Cancel();
        _monitoringTask?.Wait(TimeSpan.FromSeconds(2));
        _cancellationTokenSource?.Dispose();
        _cancellationTokenSource = null;
    }

    private async Task MonitorClipboardAsync(CancellationToken cancellationToken)
    {
        System.Diagnostics.Debug.WriteLine("[ClipboardMonitor] MonitorClipboardAsync started");
        Console.WriteLine("[ClipboardMonitor] MonitorClipboardAsync started");
        
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await CheckClipboardAsync();
            }
            catch (Exception ex)
            {
                // Log error si es necesario
                System.Diagnostics.Debug.WriteLine($"[ClipboardMonitor] Error monitoring clipboard: {ex.Message}");
                Console.WriteLine($"[ClipboardMonitor] Error monitoring clipboard: {ex.Message}");
            }

            // Polling cada 500ms
            await Task.Delay(500, cancellationToken);
        }
        
        System.Diagnostics.Debug.WriteLine("[ClipboardMonitor] MonitorClipboardAsync stopped");
        Console.WriteLine("[ClipboardMonitor] MonitorClipboardAsync stopped");
    }

    private async Task CheckClipboardAsync()
    {
        var app = Application.Current;
        if (app?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
        {
            System.Diagnostics.Debug.WriteLine("[ClipboardMonitor] No desktop application lifetime");
            return;
        }

        var clipboard = desktop.MainWindow?.Clipboard;
        if (clipboard == null)
        {
            System.Diagnostics.Debug.WriteLine("[ClipboardMonitor] Clipboard is null");
            return;
        }

        try
        {
            // Obtener formatos disponibles en el portapapeles
            var formats = await clipboard.GetFormatsAsync();
            if (formats == null || formats.Length == 0)
            {
                // No log aquí para no saturar, solo cuando hay contenido
                return;
            }
            
            var formatsList = formats.ToList();
            System.Diagnostics.Debug.WriteLine($"[ClipboardMonitor] Clipboard formats: {string.Join(", ", formatsList)}");
            
            // Verificar si hay imagen primero (para evitar que texto con formato se detecte como imagen)
            bool hasImageFormat = formatsList.Any(f => 
                f.Contains("image", StringComparison.OrdinalIgnoreCase) || 
                f == "PNG" || f == "JPEG" || f == "BMP");
            
            if (hasImageFormat)
            {
                System.Diagnostics.Debug.WriteLine("[ClipboardMonitor] Image format detected");
                Console.WriteLine("[ClipboardMonitor] Image format detected");
                
                // Intentar obtener imagen
                Bitmap? bitmap = null;
                
                // Intentar obtener imagen usando diferentes métodos
                // Método 1: Intentar con GetDataAsync para diferentes formatos
                foreach (var format in formatsList.Where(f => f.Contains("image", StringComparison.OrdinalIgnoreCase) || f == "PNG" || f == "JPEG" || f == "BMP" || f == "image/png" || f == "image/jpeg"))
                {
                    try
                    {
                        System.Diagnostics.Debug.WriteLine($"[ClipboardMonitor] Trying to get image with format: {format}");
                        Console.WriteLine($"[ClipboardMonitor] Trying to get image with format: {format}");
                        
                        var imageData = await clipboard.GetDataAsync(format);
                        System.Diagnostics.Debug.WriteLine($"[ClipboardMonitor] GetDataAsync returned: {imageData?.GetType().Name ?? "null"}");
                        Console.WriteLine($"[ClipboardMonitor] GetDataAsync returned: {imageData?.GetType().Name ?? "null"}");
                        
                        if (imageData is Bitmap bmp)
                        {
                            bitmap = bmp;
                            System.Diagnostics.Debug.WriteLine($"[ClipboardMonitor] Image obtained: {bmp.PixelSize.Width}x{bmp.PixelSize.Height}");
                            Console.WriteLine($"[ClipboardMonitor] Image obtained: {bmp.PixelSize.Width}x{bmp.PixelSize.Height}");
                            break;
                        }
                        else if (imageData is byte[] bytes)
                        {
                            // Calcular hash desde los bytes ANTES de procesar
                            var bytesBase64 = Convert.ToBase64String(bytes);
                            var bytesHash = HashService.CalculateHash("image", bytesBase64);
                            
                            // Verificar si ya procesamos esta imagen
                            if (bytesHash == _lastImageHash)
                            {
                                System.Diagnostics.Debug.WriteLine("[ClipboardMonitor] Image hash matches (from bytes), skipping (duplicate)");
                                Console.WriteLine("[ClipboardMonitor] Image hash matches (from bytes), skipping (duplicate)");
                                // No procesar, es la misma imagen
                                return;
                            }
                            
                            System.Diagnostics.Debug.WriteLine($"[ClipboardMonitor] Got byte array, length: {bytes.Length}, hash: {bytesHash.Substring(0, Math.Min(16, bytesHash.Length))}...");
                            Console.WriteLine($"[ClipboardMonitor] Got byte array, length: {bytes.Length}, hash: {bytesHash.Substring(0, Math.Min(16, bytesHash.Length))}...");
                            
                            // ACTUALIZAR HASH INMEDIATAMENTE para evitar procesar múltiples veces
                            _lastImageHash = bytesHash;
                            
                            try
                            {
                                using var stream = new MemoryStream(bytes);
                                bitmap = new Bitmap(stream);
                                System.Diagnostics.Debug.WriteLine($"[ClipboardMonitor] Bitmap created from bytes: {bitmap.PixelSize.Width}x{bitmap.PixelSize.Height}");
                                Console.WriteLine($"[ClipboardMonitor] Bitmap created from bytes: {bitmap.PixelSize.Width}x{bitmap.PixelSize.Height}");
                                
                                // Convertir a Base64 y llamar callback
                                var imageBase64 = await ConvertImageToBase64Async(bitmap);
                                if (!string.IsNullOrEmpty(imageBase64))
                                {
                                    // Verificar hash una vez más (debería coincidir)
                                    var verifyHash = HashService.CalculateHash("image", imageBase64);
                                    if (verifyHash != bytesHash)
                                    {
                                        System.Diagnostics.Debug.WriteLine($"[ClipboardMonitor] WARNING: Hash mismatch! Bytes hash: {bytesHash.Substring(0, 16)}..., Base64 hash: {verifyHash.Substring(0, 16)}...");
                                        // Usar el hash de Base64 como referencia
                                        _lastImageHash = verifyHash;
                                    }
                                    
                                    System.Diagnostics.Debug.WriteLine($"[ClipboardMonitor] Image converted to Base64, length: {imageBase64.Length}");
                                    Console.WriteLine($"[ClipboardMonitor] Image converted to Base64, length: {imageBase64.Length}");
                                    
                                    // Resetear hash de texto para permitir texto después de imagen
                                    _lastTextHash = string.Empty;
                                    
                                    System.Diagnostics.Debug.WriteLine("[ClipboardMonitor] New image detected, calling callback");
                                    Console.WriteLine("[ClipboardMonitor] New image detected, calling callback");
                                    
                                    if (_onImageCopied != null)
                                    {
                                        await _onImageCopied(imageBase64, "image/png");
                                        System.Diagnostics.Debug.WriteLine("[ClipboardMonitor] Image callback executed");
                                        Console.WriteLine("[ClipboardMonitor] Image callback executed");
                                    }
                                    
                                    return; // Ya procesamos la imagen, salir
                                }
                            }
                            catch (Exception ex2)
                            {
                                System.Diagnostics.Debug.WriteLine($"[ClipboardMonitor] Error creating bitmap from bytes: {ex2.Message}");
                                Console.WriteLine($"[ClipboardMonitor] Error creating bitmap from bytes: {ex2.Message}");
                                // Resetear hash si falla
                                _lastImageHash = string.Empty;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[ClipboardMonitor] Error getting image with format {format}: {ex.Message}");
                        Console.WriteLine($"[ClipboardMonitor] Error getting image with format {format}: {ex.Message}");
                        // Continuar con el siguiente formato
                    }
                }
                
                // Método 2: En Linux, intentar usar xclip como fallback
                if (bitmap == null && RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
                {
                    try
                    {
                        System.Diagnostics.Debug.WriteLine("[ClipboardMonitor] Trying Linux xclip method");
                        Console.WriteLine("[ClipboardMonitor] Trying Linux xclip method");
                        
                        var processStartInfo = new ProcessStartInfo
                        {
                            FileName = "xclip",
                            Arguments = "-selection clipboard -t image/png -o",
                            RedirectStandardOutput = true,
                            RedirectStandardError = true,
                            UseShellExecute = false,
                            CreateNoWindow = true
                        };
                        
                        using var process = Process.Start(processStartInfo);
                        if (process != null)
                        {
                            await process.WaitForExitAsync();
                            
                            if (process.ExitCode == 0)
                            {
                                using var outputStream = process.StandardOutput.BaseStream;
                                using var memoryStream = new MemoryStream();
                                await outputStream.CopyToAsync(memoryStream);
                                
                                if (memoryStream.Length > 0)
                                {
                                    memoryStream.Position = 0;
                                    bitmap = new Bitmap(memoryStream);
                                    System.Diagnostics.Debug.WriteLine($"[ClipboardMonitor] Image obtained via xclip: {bitmap.PixelSize.Width}x{bitmap.PixelSize.Height}");
                                    Console.WriteLine($"[ClipboardMonitor] Image obtained via xclip: {bitmap.PixelSize.Width}x{bitmap.PixelSize.Height}");
                                }
                            }
                            else
                            {
                                var error = await process.StandardError.ReadToEndAsync();
                                System.Diagnostics.Debug.WriteLine($"[ClipboardMonitor] xclip error: {error}");
                                Console.WriteLine($"[ClipboardMonitor] xclip error: {error}");
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[ClipboardMonitor] xclip method error: {ex.Message}");
                        Console.WriteLine($"[ClipboardMonitor] xclip method error: {ex.Message}");
                    }
                }
                
                // Si llegamos aquí y bitmap != null, significa que no se procesó desde bytes
                // Esto solo debería pasar si GetDataAsync retornó un Bitmap directamente (no bytes)
                if (bitmap != null)
                {
                    var imageBase64 = await ConvertImageToBase64Async(bitmap);
                    if (!string.IsNullOrEmpty(imageBase64))
                    {
                        // Calcular hash desde Base64
                        var imageHash = HashService.CalculateHash("image", imageBase64);
                        
                        // Verificar si es una imagen nueva
                        if (imageHash != _lastImageHash)
                        {
                            _lastImageHash = imageHash;
                            // Resetear hash de texto para permitir texto después de imagen
                            _lastTextHash = string.Empty;
                            
                            System.Diagnostics.Debug.WriteLine($"[ClipboardMonitor] New image detected (from Bitmap), calling callback. Hash: {imageHash.Substring(0, Math.Min(16, imageHash.Length))}...");
                            Console.WriteLine("[ClipboardMonitor] New image detected (from Bitmap), calling callback");
                            
                            if (_onImageCopied != null)
                            {
                                await _onImageCopied(imageBase64, "image/png");
                                System.Diagnostics.Debug.WriteLine("[ClipboardMonitor] Image callback executed");
                                Console.WriteLine("[ClipboardMonitor] Image callback executed");
                            }
                            else
                            {
                                System.Diagnostics.Debug.WriteLine("[ClipboardMonitor] WARNING: _onImageCopied is null!");
                                Console.WriteLine("[ClipboardMonitor] WARNING: _onImageCopied is null!");
                            }
                            return; // Priorizar imagen si existe
                        }
                        else
                        {
                            System.Diagnostics.Debug.WriteLine("[ClipboardMonitor] Image hash matches (from Bitmap), skipping (duplicate)");
                            Console.WriteLine("[ClipboardMonitor] Image hash matches (from Bitmap), skipping (duplicate)");
                            // No hacer nada, es la misma imagen
                            return;
                        }
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine("[ClipboardMonitor] Failed to convert image to Base64");
                        Console.WriteLine("[ClipboardMonitor] Failed to convert image to Base64");
                    }
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("[ClipboardMonitor] Could not get bitmap from clipboard");
                    Console.WriteLine("[ClipboardMonitor] Could not get bitmap from clipboard");
                }
            }
            
            // Verificar si hay texto (solo si no hay imagen)
            if (formatsList.Contains("text/plain") || formatsList.Contains("TEXT") || formatsList.Any(f => f.Contains("text", StringComparison.OrdinalIgnoreCase)))
            {
                var text = await clipboard.GetTextAsync();
                if (!string.IsNullOrEmpty(text) && text.Trim().Length > 0)
                {
                    var textHash = HashService.CalculateHash("text", text);
                    if (textHash != _lastTextHash)
                    {
                        _lastTextHash = textHash;
                        // Resetear hash de imagen para permitir imagen después de texto
                        _lastImageHash = string.Empty;
                        
                        System.Diagnostics.Debug.WriteLine($"[ClipboardMonitor] New text detected, length: {text.Length}");
                        Console.WriteLine($"[ClipboardMonitor] New text detected, length: {text.Length}");
                        
                        if (_onTextCopied != null)
                        {
                            await _onTextCopied(text);
                            System.Diagnostics.Debug.WriteLine("[ClipboardMonitor] Text callback executed");
                            Console.WriteLine("[ClipboardMonitor] Text callback executed");
                        }
                        else
                        {
                            System.Diagnostics.Debug.WriteLine("[ClipboardMonitor] WARNING: _onTextCopied is null!");
                            Console.WriteLine("[ClipboardMonitor] WARNING: _onTextCopied is null!");
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            // Ignorar errores de acceso al portapapeles
            System.Diagnostics.Debug.WriteLine($"Error accessing clipboard: {ex.Message}");
        }
    }

    private Task<string?> ConvertImageToBase64Async(Bitmap? bitmap)
    {
        if (bitmap == null) return Task.FromResult<string?>(null);

        try
        {
            using var memoryStream = new MemoryStream();
            
            // Guardar como PNG
            bitmap.Save(memoryStream);
            var imageBytes = memoryStream.ToArray();
            
            return Task.FromResult<string?>(Convert.ToBase64String(imageBytes));
        }
        catch
        {
            return Task.FromResult<string?>(null);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;

        StopMonitoring();
        _disposed = true;
    }
}

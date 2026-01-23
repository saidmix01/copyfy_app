using System;
using System.Threading;
using System.Threading.Tasks;
using SharpHook;
using SharpHook.Native;

namespace Copyfy.Services;

/// <summary>
/// Servicio para gestionar hotkeys globales (atajos de teclado que funcionan sin foco).
/// Multiplataforma: Windows, Linux, macOS.
/// </summary>
public class GlobalHotkeyService : IDisposable
{
    private TaskPoolGlobalHook? _hook;
    private bool _disposed = false;
    private bool _isRegistered = false;
    private bool _altPressed = false;

    /// <summary>
    /// Evento que se dispara cuando se presiona el hotkey registrado.
    /// </summary>
    public event EventHandler? HotkeyPressed;

    /// <summary>
    /// Registra el hotkey Alt + X.
    /// </summary>
    public void RegisterAltX()
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(GlobalHotkeyService));

        if (_isRegistered)
            return;

        try
        {
            _hook = new TaskPoolGlobalHook();
            
            // Rastrear estado de Alt
            _hook.KeyPressed += (sender, e) =>
            {
                try
                {
                    var keyCode = e.Data.KeyCode;
                    
                    // Verificar si es Alt
                    if (keyCode == KeyCode.VcLeftAlt || keyCode == KeyCode.VcRightAlt)
                    {
                        _altPressed = true;
                    }
                    // Verificar si es X y Alt está presionado
                    else if (keyCode == KeyCode.VcX && _altPressed)
                    {
                        // Resetear inmediatamente para evitar disparos múltiples
                        _altPressed = false;
                        HotkeyPressed?.Invoke(this, EventArgs.Empty);
                    }
                    // Si se presiona cualquier otra tecla mientras Alt está presionado, resetear
                    else if (_altPressed)
                    {
                        _altPressed = false;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[GlobalHotkeyService] Error procesando hotkey: {ex.Message}");
                }
            };
            
            // Resetear estado de Alt cuando se suelta
            _hook.KeyReleased += (sender, e) =>
            {
                try
                {
                    var keyCode = e.Data.KeyCode;
                    if (keyCode == KeyCode.VcLeftAlt || keyCode == KeyCode.VcRightAlt)
                    {
                        _altPressed = false;
                    }
                }
                catch
                {
                    // Ignorar errores en key release
                }
            };

            _hook.RunAsync();
            _isRegistered = true;

            System.Diagnostics.Debug.WriteLine("[GlobalHotkeyService] Hotkey Alt + X registrado");
            Console.WriteLine("[GlobalHotkeyService] Hotkey Alt + X registrado");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[GlobalHotkeyService] Error registrando hotkey: {ex.Message}");
            Console.WriteLine($"[GlobalHotkeyService] Error registrando hotkey: {ex.Message}");
        }
    }

    /// <summary>
    /// Desregistra el hotkey y libera recursos.
    /// </summary>
    public void Unregister()
    {
        if (!_isRegistered || _hook == null)
            return;

        try
        {
            _hook.Dispose();
            _hook = null;
            _isRegistered = false;

            System.Diagnostics.Debug.WriteLine("[GlobalHotkeyService] Hotkey desregistrado");
            Console.WriteLine("[GlobalHotkeyService] Hotkey desregistrado");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[GlobalHotkeyService] Error desregistrando hotkey: {ex.Message}");
            Console.WriteLine($"[GlobalHotkeyService] Error desregistrando hotkey: {ex.Message}");
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        Unregister();
        _disposed = true;
    }
}

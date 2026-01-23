using System;
using System.Threading.Tasks;
using Copyfy.Models;
using Copyfy.Repositories;
using Copyfy.Services;

namespace Copyfy.Services;

/// <summary>
/// Servicio de pipeline para procesamiento de items del portapapeles.
/// Implementa el flujo completo: detección → normalización → hash → deduplicación → persistencia → evento.
/// Todo ejecutado en background threads, solo eventos en UI thread.
/// </summary>
public class ClipboardPipelineService
{
    private readonly ClipboardRepository _repository;
    private readonly ImageService _imageService;
    private readonly string _deviceId;
    
    /// <summary>
    /// Evento emitido cuando se procesa un item (nuevo o actualizado).
    /// Se emite en background thread, el suscriptor debe usar Dispatcher si necesita actualizar UI.
    /// </summary>
    public event EventHandler<ClipboardItemProcessedEventArgs>? ItemProcessed;
    
    public ClipboardPipelineService(
        ClipboardRepository repository,
        ImageService imageService,
        string deviceId)
    {
        _repository = repository;
        _imageService = imageService;
        _deviceId = deviceId;
    }
    
    /// <summary>
    /// Procesa texto del portapapeles siguiendo el pipeline completo.
    /// </summary>
    public async Task ProcessTextAsync(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }
        
        await Task.Run(async () =>
        {
            try
            {
                // 1. Normalizar contenido
                var normalizedText = NormalizeText(text);
                
                // 2. Generar ContentHash
                var contentHash = HashService.CalculateHash("text", normalizedText);
                
                // 3. Deduplicación
                var existing = _repository.GetByContentHash(contentHash);
                
                ClipboardItem processedItem;
                
                if (existing != null)
                {
                    // Item ya existe: actualizar UpdatedAt y mantener IsFavorite
                    var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    existing.UpdatedAt = now;
                    existing.Version++;
                    _repository.Update(existing);
                    
                    processedItem = existing;
                }
                else
                {
                    // Nuevo item: crear y persistir
                    var newItem = new ClipboardItem
                    {
                        Id = Guid.NewGuid().ToString(),
                        Type = "text",
                        TextContent = normalizedText,
                        Value = normalizedText,
                        MimeType = "text/plain",
                        SizeBytes = System.Text.Encoding.UTF8.GetByteCount(normalizedText),
                        ContentHash = contentHash,
                        Hash = contentHash, // Mantener compatibilidad
                        DeviceId = _deviceId,
                        IsFavorite = false,
                        Favorite = false, // Mantener compatibilidad
                        IsDeleted = false,
                        Version = 1,
                        CreatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                        UpdatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
                    };
                    
                    await _repository.AddOrUpdateAsync(newItem);
                    processedItem = newItem;
                }
                
                // 4. Emitir evento interno
                ItemProcessed?.Invoke(this, new ClipboardItemProcessedEventArgs(processedItem, existing != null));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ClipboardPipelineService] Error processing text: {ex.Message}");
                Console.WriteLine($"[ClipboardPipelineService] Error processing text: {ex.Message}");
            }
        });
    }
    
    /// <summary>
    /// Procesa imagen del portapapeles siguiendo el pipeline completo.
    /// </summary>
    public async Task ProcessImageAsync(string imageBase64, string mimeType = "image/png")
    {
        if (string.IsNullOrWhiteSpace(imageBase64) || imageBase64.Length < 100)
        {
            return;
        }
        
        await Task.Run(async () =>
        {
            try
            {
                // 1. Normalizar contenido (Base64 ya está normalizado)
                var normalizedBase64 = imageBase64.Trim();
                
                // 2. Generar ContentHash
                var contentHash = HashService.CalculateHash("image", normalizedBase64);
                
                // 3. Deduplicación
                var existing = _repository.GetByContentHash(contentHash);
                
                ClipboardItem processedItem;
                
                if (existing != null)
                {
                    // Item ya existe: actualizar UpdatedAt y mantener IsFavorite
                    var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    existing.UpdatedAt = now;
                    existing.Version++;
                    _repository.Update(existing);
                    
                    processedItem = existing;
                }
                else
                {
                    // Nuevo item: crear y persistir
                    var newItem = new ClipboardItem
                    {
                        Id = Guid.NewGuid().ToString(),
                        Type = "image",
                        ImageBase64 = normalizedBase64,
                        Value = normalizedBase64,
                        MimeType = mimeType,
                        SizeBytes = (normalizedBase64.Length * 3) / 4, // Aproximación Base64
                        ContentHash = contentHash,
                        Hash = contentHash, // Mantener compatibilidad
                        DeviceId = _deviceId,
                        IsFavorite = false,
                        Favorite = false, // Mantener compatibilidad
                        IsDeleted = false,
                        Version = 1,
                        CreatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                        UpdatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
                    };
                    
                    // Guardar imagen físicamente en disco
                    try
                    {
                        newItem.PhysicalPath = await _imageService.SaveImageToDisk(newItem.Id, normalizedBase64, mimeType);
                        newItem.ImagePath = newItem.PhysicalPath; // Mantener compatibilidad
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[ClipboardPipelineService] Error saving image to disk: {ex.Message}");
                        // Continuar aunque falle guardar en disco (Base64 está en BD)
                    }
                    
                    await _repository.AddOrUpdateAsync(newItem);
                    processedItem = newItem;
                }
                
                // 4. Emitir evento interno
                ItemProcessed?.Invoke(this, new ClipboardItemProcessedEventArgs(processedItem, existing != null));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ClipboardPipelineService] Error processing image: {ex.Message}");
                Console.WriteLine($"[ClipboardPipelineService] Error processing image: {ex.Message}");
            }
        });
    }
    
    /// <summary>
    /// Normaliza texto: trim y normalización de espacios.
    /// </summary>
    private static string NormalizeText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }
        
        // Normalizar espacios en blanco múltiples a uno solo
        return System.Text.RegularExpressions.Regex.Replace(text.Trim(), @"\s+", " ");
    }
}

/// <summary>
/// Argumentos del evento ItemProcessed.
/// </summary>
public class ClipboardItemProcessedEventArgs : EventArgs
{
    public ClipboardItem Item { get; }
    public bool WasUpdated { get; }
    
    public ClipboardItemProcessedEventArgs(ClipboardItem item, bool wasUpdated)
    {
        Item = item;
        WasUpdated = wasUpdated;
    }
}

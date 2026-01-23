using System;

namespace Copyfy.Models;

/// <summary>
/// Modelo de datos para items del portapapeles.
/// Diseñado para sincronización futura (offline-first).
/// </summary>
public class ClipboardItem
{
    /// <summary>
    /// UUID como string (clave primaria)
    /// </summary>
    public string Id { get; set; } = string.Empty;
    
    /// <summary>
    /// Tipo: 'text' o 'image'
    /// </summary>
    public string Type { get; set; } = "text";
    
    /// <summary>
    /// Contenido de texto (null si es imagen)
    /// </summary>
    public string? TextContent { get; set; }
    
    /// <summary>
    /// Imagen en Base64 (siempre presente para imágenes)
    /// </summary>
    public string? ImageBase64 { get; set; }
    
    /// <summary>
    /// Ruta relativa al archivo de imagen en disco
    /// Formato: images/{uuid}.png
    /// </summary>
    public string? ImagePath { get; set; }
    
    /// <summary>
    /// Si es favorito
    /// </summary>
    public bool Favorite { get; set; }
    
    /// <summary>
    /// MIME type (ej: "text/plain", "image/png")
    /// </summary>
    public string? MimeType { get; set; }
    
    /// <summary>
    /// Tamaño en bytes
    /// </summary>
    public long? SizeBytes { get; set; }
    
    /// <summary>
    /// Hash SHA256 de (type + content) para deduplicación
    /// </summary>
    public string Hash { get; set; } = string.Empty;
    
    /// <summary>
    /// Aplicación origen (opcional)
    /// </summary>
    public string? SourceApp { get; set; }
    
    /// <summary>
    /// Timestamp de creación (Unix timestamp en segundos)
    /// </summary>
    public long CreatedAt { get; set; }
    
    /// <summary>
    /// Timestamp de última actualización (Unix timestamp en segundos)
    /// </summary>
    public long UpdatedAt { get; set; }
    
    // Campos para sincronización futura (no usados aún)
    public string? DeviceId { get; set; }
    public int Version { get; set; } = 1;
    public bool IsDeleted { get; set; } = false;
}

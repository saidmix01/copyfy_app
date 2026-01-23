using System;

namespace Copyfy.Models;

/// <summary>
/// Modelo de datos para items del portapapeles.
/// Diseñado para sincronización futura (offline-first).
/// </summary>
public class ClipboardItem
{
    /// <summary>
    /// UUID como string (clave primaria) - Guid generado como string para compatibilidad con LiteDB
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
    /// Ruta física completa (alias de ImagePath para compatibilidad con requerimientos)
    /// </summary>
    public string? PhysicalPath
    {
        get => ImagePath;
        set => ImagePath = value;
    }
    
    /// <summary>
    /// Si es favorito
    /// </summary>
    public bool Favorite { get; set; }
    
    /// <summary>
    /// Si es favorito (alias de Favorite para compatibilidad con requerimientos)
    /// </summary>
    public bool IsFavorite
    {
        get => Favorite;
        set => Favorite = value;
    }
    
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
    /// Hash SHA256 de contenido para deduplicación (alias de Hash para compatibilidad con requerimientos)
    /// </summary>
    public string ContentHash
    {
        get => Hash;
        set => Hash = value;
    }
    
    /// <summary>
    /// Aplicación origen (opcional)
    /// </summary>
    public string? SourceApp { get; set; }
    
    /// <summary>
    /// Timestamp de creación (Unix timestamp en segundos)
    /// </summary>
    public long CreatedAt { get; set; }
    
    /// <summary>
    /// Timestamp de creación como DateTime (propiedad calculada)
    /// </summary>
    public DateTime CreatedAtDateTime
    {
        get => DateTimeOffset.FromUnixTimeSeconds(CreatedAt).DateTime;
        set => CreatedAt = new DateTimeOffset(value).ToUnixTimeSeconds();
    }
    
    /// <summary>
    /// Timestamp de última actualización (Unix timestamp en segundos)
    /// </summary>
    public long UpdatedAt { get; set; }
    
    /// <summary>
    /// Timestamp de última actualización como DateTime (propiedad calculada)
    /// </summary>
    public DateTime UpdatedAtDateTime
    {
        get => DateTimeOffset.FromUnixTimeSeconds(UpdatedAt).DateTime;
        set => UpdatedAt = new DateTimeOffset(value).ToUnixTimeSeconds();
    }
    
    // Campos para sincronización futura
    public string? DeviceId { get; set; }
    public int Version { get; set; } = 1;
    public bool IsDeleted { get; set; } = false;
    
    /// <summary>
    /// Valor unificado: texto plano o Base64 si es imagen (para normalización)
    /// </summary>
    public string Value
    {
        get => Type == "text" ? (TextContent ?? string.Empty) : (ImageBase64 ?? string.Empty);
        set
        {
            if (Type == "text")
            {
                TextContent = value;
            }
            else
            {
                ImageBase64 = value;
            }
        }
    }
}

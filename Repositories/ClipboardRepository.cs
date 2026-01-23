using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LiteDB;
using Copyfy.Models;
using Copyfy.Services;

namespace Copyfy.Repositories;

/// <summary>
/// Repositorio para gestión de items del portapapeles.
/// Implementa deduplicación automática basada en hash SHA256.
/// </summary>
public class ClipboardRepository
{
    private readonly ILiteCollection<ClipboardItem> _collection;
    private readonly ImageService _imageService;

    public ClipboardRepository(DatabaseService dbService, ImageService imageService)
    {
        _collection = dbService.Database.GetCollection<ClipboardItem>("clipboard_items");
        _imageService = imageService;
        
        // Índices para optimización
        _collection.EnsureIndex(x => x.Hash);
        _collection.EnsureIndex(x => x.Type);
        _collection.EnsureIndex(x => x.Favorite);
        _collection.EnsureIndex(x => x.UpdatedAt);
        _collection.EnsureIndex(x => x.IsDeleted);
    }

    /// <summary>
    /// Obtiene todos los items no eliminados, ordenados por fecha de actualización.
    /// </summary>
    public IEnumerable<ClipboardItem> GetAll()
    {
        return _collection.Find(x => !x.IsDeleted)
            .OrderByDescending(x => x.UpdatedAt);
    }

    /// <summary>
    /// Obtiene solo items de texto.
    /// </summary>
    public IEnumerable<ClipboardItem> GetTextItems()
    {
        // Excluir favoritos del tab de Texto (los favoritos van al tab de Favoritos)
        return _collection.Find(x => !x.IsDeleted && x.Type == "text" && !x.Favorite)
            .OrderByDescending(x => x.UpdatedAt);
    }

    /// <summary>
    /// Obtiene solo items de imagen.
    /// </summary>
    public IEnumerable<ClipboardItem> GetImageItems()
    {
        var items = _collection.Find(x => !x.IsDeleted && x.Type == "image")
            .OrderByDescending(x => x.UpdatedAt)
            .ToList();
        
        System.Diagnostics.Debug.WriteLine($"[ClipboardRepository] GetImageItems: Found {items.Count} items");
        foreach (var item in items)
        {
            System.Diagnostics.Debug.WriteLine($"[ClipboardRepository] Image item: Id={item.Id}, HasImageBase64={!string.IsNullOrEmpty(item.ImageBase64)}, ImageBase64Length={item.ImageBase64?.Length ?? 0}");
        }
        
        return items;
    }

    /// <summary>
    /// Obtiene todos los favoritos (texto e imágenes).
    /// </summary>
    public IEnumerable<ClipboardItem> GetFavorites()
    {
        return _collection.Find(x => !x.IsDeleted && x.Favorite)
            .OrderByDescending(x => x.UpdatedAt);
    }

    /// <summary>
    /// Obtiene un item por ID.
    /// </summary>
    public ClipboardItem? GetById(string id)
    {
        return _collection.FindById(id);
    }

    /// <summary>
    /// Obtiene un item por hash (para deduplicación).
    /// </summary>
    public ClipboardItem? GetByHash(string hash)
    {
        return _collection.FindOne(x => x.Hash == hash && !x.IsDeleted);
    }

    /// <summary>
    /// Agrega o actualiza un item con deduplicación automática.
    /// Si el hash ya existe, actualiza updated_at en lugar de crear duplicado.
    /// </summary>
    public async Task<ClipboardItem> AddOrUpdateAsync(ClipboardItem item)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        
        // Calcular hash si no existe
        if (string.IsNullOrEmpty(item.Hash))
        {
            var content = item.Type == "text" 
                ? item.TextContent ?? string.Empty 
                : item.ImageBase64 ?? string.Empty;
            
            item.Hash = HashService.CalculateHash(item.Type, content);
        }
        
        // Verificar si ya existe un item con el mismo hash
        var existing = GetByHash(item.Hash);
        
        if (existing != null)
        {
            System.Diagnostics.Debug.WriteLine($"[ClipboardRepository] Duplicate detected (hash match), updating existing item. Id: {existing.Id}, Hash: {item.Hash.Substring(0, Math.Min(16, item.Hash.Length))}...");
            Console.WriteLine($"[ClipboardRepository] Duplicate detected (hash match), updating existing item. Id: {existing.Id}");
            
            // Actualizar updated_at del existente
            existing.UpdatedAt = now;
            existing.Version++;
            
            // Si se está marcando como favorito, actualizar
            if (item.Favorite)
            {
                existing.Favorite = true;
            }
            
            _collection.Update(existing);
            return existing;
        }
        
        // Crear nuevo item
        if (string.IsNullOrEmpty(item.Id))
        {
            item.Id = Guid.NewGuid().ToString();
        }
        
        item.CreatedAt = now;
        item.UpdatedAt = now;
        item.IsDeleted = false;
        item.Version = 1;
        
        // Si es imagen, guardar en disco
        if (item.Type == "image" && !string.IsNullOrEmpty(item.ImageBase64))
        {
            System.Diagnostics.Debug.WriteLine($"[ClipboardRepository] Saving image: Id={item.Id}, ImageBase64Length={item.ImageBase64.Length}");
            try
            {
                item.ImagePath = await _imageService.SaveImageToDisk(item.Id, item.ImageBase64, item.MimeType);
                System.Diagnostics.Debug.WriteLine($"[ClipboardRepository] Image saved to disk: {item.ImagePath}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ClipboardRepository] Error saving image to disk: {ex.Message}");
                // Si falla guardar en disco, continuar igual (Base64 está en BD)
            }
        }
        
        _collection.Insert(item);
        System.Diagnostics.Debug.WriteLine($"[ClipboardRepository] Item inserted: Id={item.Id}, Type={item.Type}, HasImageBase64={!string.IsNullOrEmpty(item.ImageBase64)}");
        
        // Verificar que se guardó correctamente
        var saved = _collection.FindById(item.Id);
        if (saved != null)
        {
            System.Diagnostics.Debug.WriteLine($"[ClipboardRepository] Verification: Saved item Type={saved.Type}, HasImageBase64={!string.IsNullOrEmpty(saved.ImageBase64)}, ImageBase64Length={saved.ImageBase64?.Length ?? 0}");
        }
        
        return item;
    }

    /// <summary>
    /// Actualiza un item existente.
    /// </summary>
    public bool Update(ClipboardItem item)
    {
        var existing = _collection.FindById(item.Id);
        if (existing == null) return false;
        
        item.UpdatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        item.Version = existing.Version + 1;
        
        return _collection.Update(item);
    }

    /// <summary>
    /// Marca un item como favorito o lo quita de favoritos.
    /// </summary>
    public bool ToggleFavorite(string id)
    {
        var item = _collection.FindById(id);
        if (item == null) return false;
        
        item.Favorite = !item.Favorite;
        item.UpdatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        item.Version++;
        
        return _collection.Update(item);
    }

    /// <summary>
    /// Elimina un item (soft delete).
    /// </summary>
    public bool SoftDelete(string id)
    {
        var item = _collection.FindById(id);
        if (item == null) return false;
        
        item.IsDeleted = true;
        item.UpdatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        item.Version++;
        
        // Si es imagen, eliminar archivo del disco
        if (item.Type == "image" && !string.IsNullOrEmpty(item.ImagePath))
        {
            _imageService.DeleteImageFile(item.ImagePath);
        }
        
        return _collection.Update(item);
    }

    /// <summary>
    /// Elimina permanentemente un item y su archivo de imagen si existe.
    /// </summary>
    public bool HardDelete(string id)
    {
        var item = _collection.FindById(id);
        if (item == null) return false;
        
        // Eliminar archivo de imagen si existe
        if (item.Type == "image" && !string.IsNullOrEmpty(item.ImagePath))
        {
            _imageService.DeleteImageFile(item.ImagePath);
        }
        
        return _collection.Delete(id);
    }
}

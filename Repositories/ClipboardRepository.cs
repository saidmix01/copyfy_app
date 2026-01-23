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
        _collection.EnsureIndex(x => x.Hash); // Compatibilidad con ContentHash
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
    /// Obtiene solo items de texto que NO son favoritos.
    /// Filtro: Type == Text AND IsDeleted == false AND Favorite == false
    /// Los favoritos se muestran solo en el tab de Favoritos.
    /// </summary>
    public IEnumerable<ClipboardItem> GetTextItems()
    {
        return _collection.Find(x => !x.IsDeleted && x.Type == "text" && !x.Favorite)
            .OrderByDescending(x => x.UpdatedAt);
    }

    /// <summary>
    /// Obtiene solo items de imagen que NO son favoritos.
    /// Filtro: Type == Image AND IsDeleted == false AND Favorite == false
    /// Los favoritos se muestran solo en el tab de Favoritos.
    /// </summary>
    public IEnumerable<ClipboardItem> GetImageItems()
    {
        return _collection.Find(x => !x.IsDeleted && x.Type == "image" && !x.Favorite)
            .OrderByDescending(x => x.UpdatedAt);
    }

    /// <summary>
    /// Obtiene todos los favoritos (texto e imágenes).
    /// Filtro simple: IsFavorite == true AND IsDeleted == false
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
    /// Compatible con Hash y ContentHash.
    /// </summary>
    public ClipboardItem? GetByHash(string hash)
    {
        return _collection.FindOne(x => x.Hash == hash && !x.IsDeleted);
    }
    
    /// <summary>
    /// Obtiene un item por ContentHash (para deduplicación).
    /// </summary>
    public ClipboardItem? GetByContentHash(string contentHash)
    {
        return _collection.FindOne(x => (x.Hash == contentHash || x.ContentHash == contentHash) && !x.IsDeleted);
    }

    /// <summary>
    /// Agrega o actualiza un item con deduplicación automática.
    /// Si el hash ya existe, actualiza updated_at en lugar de crear duplicado.
    /// NOTA: La deduplicación real se hace en ClipboardPipelineService.
    /// Este método solo persiste el item.
    /// </summary>
    public async Task<ClipboardItem> AddOrUpdateAsync(ClipboardItem item)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        
        // Asegurar que ContentHash y Hash estén sincronizados
        if (!string.IsNullOrEmpty(item.ContentHash) && string.IsNullOrEmpty(item.Hash))
        {
            item.Hash = item.ContentHash;
        }
        else if (!string.IsNullOrEmpty(item.Hash) && string.IsNullOrEmpty(item.ContentHash))
        {
            item.ContentHash = item.Hash;
        }
        
        // Calcular hash si no existe
        if (string.IsNullOrEmpty(item.Hash))
        {
            var content = item.Type == "text" 
                ? item.TextContent ?? string.Empty 
                : item.ImageBase64 ?? string.Empty;
            
            item.Hash = HashService.CalculateHash(item.Type, content);
            item.ContentHash = item.Hash;
        }
        
        // Crear nuevo item
        if (string.IsNullOrEmpty(item.Id))
        {
            item.Id = Guid.NewGuid().ToString();
        }
        
        // Asegurar timestamps
        if (item.CreatedAt == 0)
        {
            item.CreatedAt = now;
        }
        item.UpdatedAt = now;
        
        // Asegurar valores por defecto
        if (item.Version == 0)
        {
            item.Version = 1;
        }
        item.IsDeleted = false;
        
        // Si es imagen y no tiene PhysicalPath, guardar en disco
        if (item.Type == "image" && !string.IsNullOrEmpty(item.ImageBase64) && string.IsNullOrEmpty(item.PhysicalPath))
        {
            System.Diagnostics.Debug.WriteLine($"[ClipboardRepository] Saving image: Id={item.Id}, ImageBase64Length={item.ImageBase64.Length}");
            try
            {
                item.PhysicalPath = await _imageService.SaveImageToDisk(item.Id, item.ImageBase64, item.MimeType);
                item.ImagePath = item.PhysicalPath; // Mantener compatibilidad
                System.Diagnostics.Debug.WriteLine($"[ClipboardRepository] Image saved to disk: {item.PhysicalPath}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ClipboardRepository] Error saving image to disk: {ex.Message}");
                // Si falla guardar en disco, continuar igual (Base64 está en BD)
            }
        }
        
        _collection.Insert(item);
        System.Diagnostics.Debug.WriteLine($"[ClipboardRepository] Item inserted: Id={item.Id}, Type={item.Type}, HasImageBase64={!string.IsNullOrEmpty(item.ImageBase64)}");
        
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
        item.IsFavorite = item.Favorite; // Mantener sincronizado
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

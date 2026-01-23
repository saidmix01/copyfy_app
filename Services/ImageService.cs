using System;
using System.IO;
using System.Threading.Tasks;
using Copyfy.Models;

namespace Copyfy.Services;

/// <summary>
/// Servicio para manejo de imágenes del portapapeles.
/// Guarda imágenes como archivos físicos en disco y mantiene Base64 en BD.
/// </summary>
public class ImageService
{
    private readonly string _imagesDirectory;
    
    public ImageService()
    {
        _imagesDirectory = PathService.GetImagesDirectory();
    }
    
    /// <summary>
    /// Guarda una imagen en disco y retorna la ruta relativa.
    /// </summary>
    /// <param name="uuid">UUID del item</param>
    /// <param name="imageBase64">Imagen en Base64</param>
    /// <param name="mimeType">MIME type (para determinar extensión)</param>
    /// <returns>Ruta relativa (images/{uuid}.png)</returns>
    public async Task<string> SaveImageToDisk(string uuid, string imageBase64, string? mimeType = null)
    {
        var extension = GetExtensionFromMimeType(mimeType ?? "image/png");
        var filePath = PathService.GetImageFilePath(uuid, extension);
        
        // Decodificar Base64 a bytes
        var imageBytes = Convert.FromBase64String(imageBase64);
        
        // Guardar en disco
        await File.WriteAllBytesAsync(filePath, imageBytes);
        
        // Retornar ruta relativa
        return PathService.GetImageRelativePath(uuid, extension);
    }
    
    /// <summary>
    /// Recupera una imagen desde disco. Si no existe, la reconstruye desde Base64.
    /// </summary>
    /// <param name="item">Item del portapapeles</param>
    /// <returns>Bytes de la imagen o null si no se puede recuperar</returns>
    public async Task<byte[]?> GetImageBytes(ClipboardItem item)
    {
        if (item.Type != "image" || string.IsNullOrEmpty(item.ImagePath))
        {
            return null;
        }
        
        // Intentar leer desde disco
        var fullPath = Path.Combine(PathService.GetUserDataPath(), item.ImagePath.Replace('/', Path.DirectorySeparatorChar));
        
        if (File.Exists(fullPath))
        {
            return await File.ReadAllBytesAsync(fullPath);
        }
        
        // Si el archivo no existe, reconstruir desde Base64
        if (!string.IsNullOrEmpty(item.ImageBase64))
        {
            try
            {
                var bytes = Convert.FromBase64String(item.ImageBase64);
                
                // Guardar de nuevo en disco para futuras referencias
                var extension = Path.GetExtension(fullPath).TrimStart('.');
                if (string.IsNullOrEmpty(extension))
                {
                    extension = "png";
                }
                
                var uuid = Path.GetFileNameWithoutExtension(fullPath);
                await SaveImageToDisk(uuid, item.ImageBase64, item.MimeType);
                
                return bytes;
            }
            catch
            {
                return null;
            }
        }
        
        return null;
    }
    
    /// <summary>
    /// Elimina un archivo de imagen del disco.
    /// </summary>
    public void DeleteImageFile(string imagePath)
    {
        if (string.IsNullOrEmpty(imagePath))
        {
            return;
        }
        
        var fullPath = Path.Combine(PathService.GetUserDataPath(), imagePath.Replace('/', Path.DirectorySeparatorChar));
        
        if (File.Exists(fullPath))
        {
            try
            {
                File.Delete(fullPath);
            }
            catch
            {
                // Ignorar errores al eliminar
            }
        }
    }
    
    private static string GetExtensionFromMimeType(string mimeType)
    {
        return mimeType switch
        {
            "image/png" => "png",
            "image/jpeg" or "image/jpg" => "jpg",
            "image/gif" => "gif",
            "image/webp" => "webp",
            "image/bmp" => "bmp",
            _ => "png"
        };
    }
}

using System;
using System.IO;

namespace Copyfy.Services;

/// <summary>
/// Servicio multiplataforma para obtener rutas de la aplicación.
/// Equivalente a app.getPath('userData') de Electron.
/// </summary>
public static class PathService
{
    /// <summary>
    /// Obtiene la ruta del directorio de datos del usuario (userData).
    /// Multiplataforma: Windows, macOS, Linux
    /// </summary>
    public static string GetUserDataPath()
    {
        var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var appFolder = Path.Combine(appDataPath, "Copyfy");
        
        if (!Directory.Exists(appFolder))
        {
            Directory.CreateDirectory(appFolder);
        }
        
        return appFolder;
    }
    
    /// <summary>
    /// Obtiene la ruta del directorio de imágenes.
    /// Crea el directorio si no existe.
    /// </summary>
    public static string GetImagesDirectory()
    {
        var imagesPath = Path.Combine(GetUserDataPath(), "images");
        
        if (!Directory.Exists(imagesPath))
        {
            Directory.CreateDirectory(imagesPath);
        }
        
        return imagesPath;
    }
    
    /// <summary>
    /// Obtiene la ruta completa de un archivo de imagen.
    /// </summary>
    /// <param name="uuid">UUID del item</param>
    /// <param name="extension">Extensión del archivo (default: .png)</param>
    /// <returns>Ruta completa del archivo</returns>
    public static string GetImageFilePath(string uuid, string extension = "png")
    {
        return Path.Combine(GetImagesDirectory(), $"{uuid}.{extension}");
    }
    
    /// <summary>
    /// Obtiene la ruta relativa de una imagen (para almacenar en BD).
    /// Formato: images/{uuid}.png
    /// </summary>
    public static string GetImageRelativePath(string uuid, string extension = "png")
    {
        return Path.Combine("images", $"{uuid}.{extension}").Replace(Path.DirectorySeparatorChar, '/');
    }
    
    /// <summary>
    /// Obtiene la ruta de la base de datos.
    /// </summary>
    public static string GetDatabasePath()
    {
        return Path.Combine(GetUserDataPath(), "copyfy.db");
    }
}

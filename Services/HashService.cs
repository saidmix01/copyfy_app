using System;
using System.Security.Cryptography;
using System.Text;

namespace Copyfy.Services;

/// <summary>
/// Servicio para calcular hashes SHA256 para deduplicación.
/// </summary>
public static class HashService
{
    /// <summary>
    /// Calcula el hash SHA256 de (type + content) para deduplicación.
    /// </summary>
    /// <param name="type">Tipo del item ('text' o 'image')</param>
    /// <param name="content">Contenido (texto o Base64 de imagen)</param>
    /// <returns>Hash SHA256 en formato hexadecimal</returns>
    public static string CalculateHash(string type, string content)
    {
        var input = $"{type}:{content}";
        var bytes = Encoding.UTF8.GetBytes(input);
        
        using var sha256 = SHA256.Create();
        var hashBytes = sha256.ComputeHash(bytes);
        
        return BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
    }
}

using System;
using System.Globalization;
using System.IO;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;

namespace Copyfy.Converters;

/// <summary>
/// Convierte Base64 string a Bitmap para mostrar imágenes en la UI.
/// </summary>
public class Base64ToImageConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string base64 && !string.IsNullOrEmpty(base64))
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"[Base64ToImageConverter] Converting Base64, length: {base64.Length}");
                var bytes = System.Convert.FromBase64String(base64);
                System.Diagnostics.Debug.WriteLine($"[Base64ToImageConverter] Decoded bytes: {bytes.Length}");
                var stream = new MemoryStream(bytes);
                var bitmap = new Bitmap(stream);
                System.Diagnostics.Debug.WriteLine($"[Base64ToImageConverter] Bitmap created successfully: {bitmap.PixelSize.Width}x{bitmap.PixelSize.Height}");
                // No usar using aquí, el Bitmap necesita el stream abierto
                return bitmap;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Base64ToImageConverter] Error converting Base64 to image: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"[Base64ToImageConverter] StackTrace: {ex.StackTrace}");
                return null;
            }
        }
        System.Diagnostics.Debug.WriteLine($"[Base64ToImageConverter] Value is null or empty. Type: {value?.GetType().Name}");
        return null;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

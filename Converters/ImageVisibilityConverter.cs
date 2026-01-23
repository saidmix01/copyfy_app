using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace Copyfy.Converters;

/// <summary>
/// Convierte el tipo a visibilidad para imagen.
/// Visible si Type == "image"
/// </summary>
public class ImageVisibilityConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is string type && type == "image";
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

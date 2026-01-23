using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace Copyfy.Converters;

/// <summary>
/// Convierte el tipo a visibilidad para texto.
/// Visible si Type == "text"
/// </summary>
public class TextVisibilityConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is string type && type == "text";
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace Copyfy.Converters;

/// <summary>
/// Convierte el estado de favorito a opacidad de estrella.
/// Opacidad 1.0 si es favorito, 0.5 si no.
/// </summary>
public class FavoriteOpacityConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool isFavorite)
        {
            return isFavorite ? 1.0 : 0.5;
        }
        return 0.5;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

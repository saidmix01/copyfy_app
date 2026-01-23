using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace Copyfy.Converters;

/// <summary>
/// Convierte el estado de favorito a color de estrella.
/// Amarillo (#FFD93D) si es favorito, gris (#888888) si no.
/// </summary>
public class FavoriteColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool isFavorite)
        {
            var color = isFavorite ? Color.Parse("#FFD93D") : Color.Parse("#888888");
            return new SolidColorBrush(color);
        }
        return new SolidColorBrush(Color.Parse("#888888"));
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

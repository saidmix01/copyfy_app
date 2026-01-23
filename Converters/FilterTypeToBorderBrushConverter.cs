using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Copyfy.Models;

namespace Copyfy.Converters;

/// <summary>
/// Convierte un FilterType a BorderBrush comparándolo con un FilterType de parámetro.
/// Retorna #4A9EFF si coinciden, Transparent si no.
/// </summary>
public class FilterTypeToBorderBrushConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is FilterType selectedTab && parameter is FilterType buttonTab)
        {
            if (selectedTab == buttonTab)
            {
                return new SolidColorBrush(Color.Parse("#4A9EFF"));
            }
        }
        
        return Brushes.Transparent;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

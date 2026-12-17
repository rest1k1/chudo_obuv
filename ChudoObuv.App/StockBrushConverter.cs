using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace ChudoObuv;

public sealed class StockBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is int amount && amount <= 3
            ? new SolidColorBrush(Color.FromRgb(255, 128, 128))
            : Brushes.White;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

using System.Globalization;
using System.Windows.Data;

namespace SmartNetworkHelper.Converters;

[ValueConversion(typeof(long), typeof(string))]
public class SpeedFormatConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is long speed)
        {
            if (speed <= 0) return "--";
            if (speed >= 1000) return $"{speed / 1000.0:F1} Gbps";
            return $"{speed} Mbps";
        }
        return "--";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

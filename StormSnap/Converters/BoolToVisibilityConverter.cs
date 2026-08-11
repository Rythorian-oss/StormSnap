using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace StormSnap.Converters
{
    /// <summary>
    /// Converts boolean values to Visibility enum.
    /// Optional parameter: "Collapsed" (default) or "Hidden".
    /// </summary>
    [ValueConversion(typeof(bool), typeof(Visibility))]
    public class BoolToVisibilityConverter : IValueConverter
    {
        public static readonly BoolToVisibilityConverter Instance = new();

        /// <summary>
        /// Converts bool to Visibility.
        /// Parameter: "Hidden" to use Visibility.Hidden instead of Collapsed.
        /// </summary>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not bool boolValue)
                return Visibility.Collapsed;

            if (boolValue)
                return Visibility.Visible;

            // Check parameter for alternative false state
            if (parameter is string str && str.Equals("Hidden", StringComparison.OrdinalIgnoreCase))
                return Visibility.Hidden;

            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is Visibility visibility)
                return visibility == Visibility.Visible;

            return false;
        }
    }
}   
using System;
using System.Globalization;
using System.Windows.Data;

namespace StormSnap.Converters
{
    /// <summary>
    /// Inverts boolean values for WPF bindings.
    /// Supports nullable bools (bool?) safely.
    /// Usage: {Binding Path=IsActive, Converter={StaticResource InverseBoolConverter}}
    /// </summary>
    [ValueConversion(typeof(bool), typeof(bool))]
    [ValueConversion(typeof(bool?), typeof(bool))]
    public class InverseBoolConverter : IValueConverter
    {
        /// <summary>
        /// Singleton instance for easy XAML resource declaration.
        /// </summary>
        public static readonly InverseBoolConverter Instance = new();

        /// <summary>
        /// Converts a boolean value to its inverse.
        /// If value is null, returns true (configurable).
        /// </summary>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Handle nulls safely: if value is null, treat as false, then invert to true.
            // Change '?? true' to '?? false' if you want null to invert to false.
            if (value is bool boolValue)
            {
                return !boolValue;
            }

            if (value is bool? nullableBool)
            {
                return !nullableBool.GetValueOrDefault();
            }

            // Fallback for invalid types
            return true;
        }

        /// <summary>
        /// Converts back (inverts again).
        /// </summary>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue)
            {
                return !boolValue;
            }

            return false;
        }
    }
}   
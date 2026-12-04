using System;
using System.Globalization;
using System.Windows.Data;
using DesktopTasks.Models;

namespace DesktopTasks.Converters
{
    public class PriorityTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value is TaskPriority priority ? priority switch
            {
                TaskPriority.Low => "低",
                TaskPriority.High => "高",
                _ => "普通"
            } : string.Empty;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => System.Windows.Data.Binding.DoNothing;
    }
}

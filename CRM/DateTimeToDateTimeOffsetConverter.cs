using Microsoft.UI.Xaml.Data;
using System;

namespace CRM
{
    /// <summary>Binds DateTime? view model properties to CalendarDatePicker.Date (DateTimeOffset?).</summary>
    public class DateTimeToDateTimeOffsetConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, string language)
        {
            return value is DateTime dt ? new DateTimeOffset(dt) : null;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, string language)
        {
            return value is DateTimeOffset dto ? dto.DateTime : null;
        }
    }
}

using System;
using System.Windows.Data;
using System.Windows.Media;

namespace CarServiceARM;

public class StockToColorConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        // Проверяем, пришли ли оба биндинга и является ли первый числом
        if (values != null && values.Length >= 2 && values[0] is int quantity)
        {
            int limit = 5; // Значение по умолчанию, если поле ввода пустое

            // Парсим динамический лимит, который ввёл пользователь в TxtStockLimit
            if (values[1] != null && int.TryParse(values[1].ToString(), out int customLimit))
            {
                limit = customLimit;
            }

            // Если остаток меньше лимита — подсвечиваем ячейку мягким красным
            if (quantity < limit)
            {
                return new SolidColorBrush(Color.FromRgb(255, 205, 210));
            }
        }

        return Brushes.Transparent;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, System.Globalization.CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
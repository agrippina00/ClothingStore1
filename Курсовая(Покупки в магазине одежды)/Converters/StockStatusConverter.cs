using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace Курсовая_Покупки_в_магазине_одежды_.Converters
{
    public class StockStatusConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int stock)
            {
                // Определяем текст статуса
                string statusText;
                if (stock > 10)
                    statusText = "В наличии";
                else if (stock > 0)
                    statusText = "Мало";
                else
                    statusText = "Нет в наличии";

                // Определяем цвет фона
                Brush backgroundColor;
                if (stock > 10)
                    backgroundColor = new SolidColorBrush(Color.FromRgb(46, 125, 50)); // Зеленый
                else if (stock > 0)
                    backgroundColor = new SolidColorBrush(Color.FromRgb(245, 127, 23)); // Оранжевый
                else
                    backgroundColor = new SolidColorBrush(Color.FromRgb(211, 47, 47)); // Красный

                // Возвращаем либо цвет, либо текст в зависимости от параметра
                if (parameter != null && parameter.ToString() == "Text")
                    return statusText;

                return backgroundColor;
            }
            return new SolidColorBrush(Colors.Gray);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
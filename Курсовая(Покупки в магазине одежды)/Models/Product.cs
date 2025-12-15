using System;
using System.ComponentModel;

namespace Курсовая_Покупки_в_магазине_одежды_.Models
{
    public class Product : INotifyPropertyChanged
    {
        private int _stock;
        private bool _isAvailable;

        public int Id { get; set; }
        public string SKU { get; set; }
        public string Name { get; set; }
        public int? CategoryId { get; set; }
        public string Category { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }
        public decimal? CostPrice { get; set; }

        public int Stock
        {
            get => _stock;
            set
            {
                if (_stock != value)
                {
                    _stock = value;
                    OnPropertyChanged(nameof(Stock));
                    OnPropertyChanged(nameof(StockStatus));
                    UpdateStockStatus();
                }
            }
        }

        public int? MinStockLevel { get; set; }
        public string Size { get; set; }
        public string Color { get; set; }
        public string Brand { get; set; }
        public string Material { get; set; }
        public string Gender { get; set; }

        public bool IsAvailable
        {
            get => _isAvailable;
            set
            {
                if (_isAvailable != value)
                {
                    _isAvailable = value;
                    OnPropertyChanged(nameof(IsAvailable));
                }
            }
        }

        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public DateTime? UpdatedDate { get; set; }
        public bool IsNew { get; set; } = true;
        public decimal? Discount { get; set; }
        public decimal? Rating { get; set; }

        // Добавьте эти свойства для работы с текстовыми полями
        public string StockText
        {
            get => Stock.ToString();
            set
            {
                if (int.TryParse(value, out int stockValue))
                {
                    Stock = stockValue;
                }
            }
        }

        public string PriceText
        {
            get => Price.ToString();
            set
            {
                if (decimal.TryParse(value, out decimal priceValue))
                {
                    Price = priceValue;
                }
            }
        }

        public string StockStatus
        {
            get
            {
                if (Stock == 0)
                    return "Нет в наличии";
                else if (Stock <= 5)
                    return "Мало";
                else
                    return "В наличии";
            }
        }

        public void UpdateStockStatus()
        {
            IsAvailable = Stock > 0;
            OnPropertyChanged(nameof(StockStatus));
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
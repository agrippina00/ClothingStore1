using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using Курсовая_Покупки_в_магазине_одежды_.Models;
using Курсовая_Покупки_в_магазине_одежды_.Services;
using Курсовая_Покупки_в_магазине_одежды_.Views;

namespace Курсовая_Покупки_в_магазине_одежды_.ViewModels
{
    public class ProductsViewModel : INotifyPropertyChanged
    {
        private readonly ProductService _productService;
        private ObservableCollection<Product> _products;
        private ObservableCollection<Product> _filteredProducts;
        private string _searchText;
        private string _selectedCategory;
        private string _selectedStatus;
        private string _selectedSort;
        private string _minPriceText;
        private string _maxPriceText;
        private string _minStockText;
        private string _maxStockText;
        private List<string> _categories;
        private List<string> _statuses;
        private List<string> _sortOptions;
        private Product _selectedProduct;

        public ProductsViewModel(ProductService productService)
        {
            _productService = productService;
            _products = new ObservableCollection<Product>();
            _filteredProducts = new ObservableCollection<Product>();

            InitializeCollections();
            InitializeCommands();

            LoadProductsFromDatabase();
        }

        private void InitializeCollections()
        {
            Statuses = new List<string>
            {
                "Все статусы",
                "В наличии",
                "Мало",
                "Нет в наличии"
            };

            SortOptions = new List<string>
            {
                "По названию",
                "По цене (возрастание)",
                "По цене (убывание)",
                "По остатку (возрастание)",
                "По остатку (убывание)",
                "По дате добавления"
            };

            Categories = new List<string> { "Все категории" };
            SelectedStatus = "Все статусы";
            SelectedSort = "По названию";
            MinPriceText = "от";
            MaxPriceText = "до";
            MinStockText = "от";
            MaxStockText = "до";
        }

        private void InitializeCommands()
        {
  
            ViewProductCommand = new RelayCommand(ViewProduct,
                parameter => SelectedProduct != null);
            DeleteProductCommand = new RelayCommand(DeleteProduct,
                parameter => SelectedProduct != null);
            ResetFiltersCommand = new RelayCommand(ResetFilters);
            ExportCommand = new RelayCommand(Export,
                parameter => FilteredProducts != null && FilteredProducts.Count > 0);
            RefreshCommand = new RelayCommand(Refresh);
        }

        // Свойства
        public Product SelectedProduct
        {
            get => _selectedProduct;
            set
            {
                _selectedProduct = value;
                OnPropertyChanged();
            }
        }

        public ObservableCollection<Product> Products
        {
            get => _products;
            set
            {
                _products = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ProductsCount));
                ApplyFilters();
            }
        }

        public ObservableCollection<Product> FilteredProducts
        {
            get => _filteredProducts;
            set
            {
                _filteredProducts = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(FilteredProductsCount));
                OnPropertyChanged(nameof(FilteredCountText));
                OnPropertyChanged(nameof(StockStatsText));
            }
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                _searchText = value;
                OnPropertyChanged();
                ApplyFilters();
            }
        }

        public string SelectedCategory
        {
            get => _selectedCategory;
            set
            {
                _selectedCategory = value;
                OnPropertyChanged();
                ApplyFilters();
            }
        }

        public string SelectedStatus
        {
            get => _selectedStatus;
            set
            {
                _selectedStatus = value;
                OnPropertyChanged();
                ApplyFilters();
            }
        }

        public string SelectedSort
        {
            get => _selectedSort;
            set
            {
                _selectedSort = value;
                OnPropertyChanged();
                ApplyFilters();
            }
        }

        public string MinPriceText
        {
            get => _minPriceText;
            set
            {
                _minPriceText = value;
                OnPropertyChanged();
                ApplyFilters();
            }
        }

        public string MaxPriceText
        {
            get => _maxPriceText;
            set
            {
                _maxPriceText = value;
                OnPropertyChanged();
                ApplyFilters();
            }
        }

        public string MinStockText
        {
            get => _minStockText;
            set
            {
                _minStockText = value;
                OnPropertyChanged();
                ApplyFilters();
            }
        }

        public string MaxStockText
        {
            get => _maxStockText;
            set
            {
                _maxStockText = value;
                OnPropertyChanged();
                ApplyFilters();
            }
        }

        public List<string> Categories
        {
            get => _categories;
            set
            {
                _categories = value;
                OnPropertyChanged();
            }
        }

        public List<string> Statuses
        {
            get => _statuses;
            set
            {
                _statuses = value;
                OnPropertyChanged();
            }
        }

        public List<string> SortOptions
        {
            get => _sortOptions;
            set
            {
                _sortOptions = value;
                OnPropertyChanged();
            }
        }

        public int ProductsCount => Products?.Count ?? 0;
        public int FilteredProductsCount => FilteredProducts?.Count ?? 0;
        public string FilteredCountText => $"Найдено: {FilteredProductsCount} из {ProductsCount}";

        public string StockStatsText
        {
            get
            {
                if (FilteredProducts == null || FilteredProducts.Count == 0)
                    return "Всего: 0 товаров";

                int total = FilteredProductsCount;
                int inStock = FilteredProducts.Count(p => p.Stock > 5);
                int lowStock = FilteredProducts.Count(p => p.Stock > 0 && p.Stock <= 5);
                int outOfStock = FilteredProducts.Count(p => p.Stock == 0);

                return $"Всего: {total} товаров | ✅ В наличии (>5): {inStock} | ⚠️ Мало (1-5): {lowStock} | ❌ Нет в наличии: {outOfStock}";
            }
        }

        // Команды
        public ICommand AddProductCommand { get; private set; }
        public ICommand EditProductCommand { get; private set; }
        public ICommand ViewProductCommand { get; private set; }
        public ICommand DeleteProductCommand { get; private set; }
        public ICommand ResetFiltersCommand { get; private set; }
        public ICommand ExportCommand { get; private set; }
        public ICommand RefreshCommand { get; private set; }

        public void LoadProductsFromDatabase()
        {
            try
            {
                var products = _productService.GetAllProducts();
                Products = new ObservableCollection<Product>(products);

                if (products.Any())
                {
                    var dbCategories = _productService.GetAllCategories();
                    var allCategories = new List<string> { "Все категории" };
                    allCategories.AddRange(dbCategories);

                    Categories = allCategories;
                    SelectedCategory = "Все категории";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки товаров: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Исправлено: сделал методы публичными
        public void Refresh(object parameter = null)
        {
            LoadProductsFromDatabase();
        }

        private void ApplyFilters()
        {
            if (Products == null || Products.Count == 0)
            {
                FilteredProducts = new ObservableCollection<Product>();
                return;
            }

            var filtered = Products.AsEnumerable();

            if (!string.IsNullOrEmpty(SearchText))
            {
                string searchLower = SearchText.ToLower();
                filtered = filtered.Where(p =>
                    (p.Name != null && p.Name.ToLower().Contains(searchLower)) ||
                    (p.SKU != null && p.SKU.ToLower().Contains(searchLower)) ||
                    (p.Category != null && p.Category.ToLower().Contains(searchLower)) ||
                    (p.Brand != null && p.Brand.ToLower().Contains(searchLower)) ||
                    (p.Color != null && p.Color.ToLower().Contains(searchLower)) ||
                    (p.Description != null && p.Description.ToLower().Contains(searchLower)));
            }

            if (SelectedCategory != "Все категории" && !string.IsNullOrEmpty(SelectedCategory))
            {
                filtered = filtered.Where(p => p.Category == SelectedCategory);
            }

            if (SelectedStatus != "Все статусы")
            {
                if (SelectedStatus == "В наличии")
                    filtered = filtered.Where(p => p.Stock > 5);
                else if (SelectedStatus == "Мало")
                    filtered = filtered.Where(p => p.Stock > 0 && p.Stock <= 5);
                else if (SelectedStatus == "Нет в наличии")
                    filtered = filtered.Where(p => p.Stock == 0);
            }

            if (decimal.TryParse(MinPriceText, out decimal minPrice) && MinPriceText != "от")
                filtered = filtered.Where(p => p.Price >= minPrice);

            if (decimal.TryParse(MaxPriceText, out decimal maxPrice) && MaxPriceText != "до")
                filtered = filtered.Where(p => p.Price <= maxPrice);

            if (int.TryParse(MinStockText, out int minStock) && MinStockText != "от")
                filtered = filtered.Where(p => p.Stock >= minStock);

            if (int.TryParse(MaxStockText, out int maxStock) && MaxStockText != "до")
                filtered = filtered.Where(p => p.Stock <= maxStock);

            if (SelectedSort == "По цене (возрастание)")
                filtered = filtered.OrderBy(p => p.Price);
            else if (SelectedSort == "По цене (убывание)")
                filtered = filtered.OrderByDescending(p => p.Price);
            else if (SelectedSort == "По остатку (возрастание)")
                filtered = filtered.OrderBy(p => p.Stock);
            else if (SelectedSort == "По остатку (убывание)")
                filtered = filtered.OrderByDescending(p => p.Stock);
            else if (SelectedSort == "По дате добавления")
                filtered = filtered.OrderByDescending(p => p.CreatedDate);
            else
                filtered = filtered.OrderBy(p => p.Name);

            FilteredProducts = new ObservableCollection<Product>(filtered);
        }

        // Исправлено: сделал метод публичным
        public void ResetFilters(object parameter)
        {
            SearchText = "";
            SelectedCategory = "Все категории";
            SelectedStatus = "Все статусы";
            SelectedSort = "По названию";
            MinPriceText = "от";
            MaxPriceText = "до";
            MinStockText = "от";
            MaxStockText = "до";
        }

        public void ViewProduct(object parameter)
        {
            if (SelectedProduct != null)
            {
                string info = $"📋 ПРОСМОТР ТОВАРА\n\n" +
                             $"🏷️ Название: {SelectedProduct.Name}\n" +
                             $"🔢 Артикул: {SelectedProduct.SKU}\n" +
                             $"📂 Категория: {SelectedProduct.Category}\n" +
                             $"💰 Цена: {SelectedProduct.Price:N0} ₽\n" +
                             $"📦 Остаток: {SelectedProduct.Stock} шт.\n" +
                             $"📊 Статус: {SelectedProduct.StockStatus}\n" +
                             $"📏 Размер: {SelectedProduct.Size ?? "Не указан"}\n" +
                             $"🎨 Цвет: {SelectedProduct.Color ?? "Не указан"}\n" +
                             $"🏭 Бренд: {SelectedProduct.Brand ?? "Не указан"}\n" +
                             $"📅 Дата добавления: {SelectedProduct.CreatedDate:dd.MM.yyyy}\n\n" +
                             $"📄 Описание:\n{SelectedProduct.Description ?? "Описание отсутствует"}";

                MessageBox.Show(info, "Просмотр товара",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        // Исправлено: сделал метод публичным
        public void DeleteProduct(object parameter)
        {
            if (SelectedProduct != null)
            {
                var result = MessageBox.Show($"Вы действительно хотите удалить товар '{SelectedProduct.Name}'?",
                    "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        if (_productService.DeleteProduct(SelectedProduct.Id))
                        {
                            LoadProductsFromDatabase();

                            MessageBox.Show($"✅ Товар '{SelectedProduct.Name}' успешно удален!",
                                "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                        else
                        {
                            MessageBox.Show("❌ Не удалось удалить товар",
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"❌ Ошибка удаления товара: {ex.Message}",
                            "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }

        // Исправлено: сделал метод публичным
        public void Export(object parameter)
        {
            try
            {
                ExportToCsv();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Ошибка при экспорте: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExportToCsv()
        {
            var saveDialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "CSV Files (*.csv)|*.csv|All files (*.*)|*.*",
                FileName = $"Товары_СтудияФ_{DateTime.Now:yyyyMMdd_HHmm}.csv",
                DefaultExt = ".csv"
            };

            if (saveDialog.ShowDialog() == true)
            {
                using (var writer = new StreamWriter(saveDialog.FileName, false, System.Text.Encoding.UTF8))
                {
                    writer.WriteLine("ID;Название;Артикул;Категория;Цена (₽);Остаток;Статус;Размер;Цвет;Бренд;Дата добавления;Описание");

                    foreach (var product in FilteredProducts)
                    {
                        string status = product.Stock == 0 ? "Нет в наличии" :
                                       product.Stock <= 5 ? "Мало" : "В наличии";

                        writer.WriteLine(
                            $"{product.Id};" +
                            $"{EscapeCsv(product.Name)};" +
                            $"{EscapeCsv(product.SKU)};" +
                            $"{EscapeCsv(product.Category)};" +
                            $"{product.Price:N2};" +
                            $"{product.Stock};" +
                            $"{status};" +
                            $"{EscapeCsv(product.Size ?? "")};" +
                            $"{EscapeCsv(product.Color ?? "")};" +
                            $"{EscapeCsv(product.Brand ?? "")};" +
                            $"{product.CreatedDate:dd.MM.yyyy};" +
                            $"{EscapeCsv(product.Description ?? "")}"
                        );
                    }
                }

                MessageBox.Show($"✅ Экспорт завершен успешно!\n\n" +
                              $"Файл: {saveDialog.FileName}\n" +
                              $"Экспортировано товаров: {FilteredProductsCount}\n\n" +
                              $"Файл сохранен в формате CSV.",
                    "Экспорт в CSV", MessageBoxButton.OK, MessageBoxImage.Information);

                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = saveDialog.FileName,
                        UseShellExecute = true
                    });
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Не удалось открыть файл: {ex.Message}",
                        "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
        }

        private string EscapeCsv(string value)
        {
            if (string.IsNullOrEmpty(value))
                return "";

            if (value.Contains(";") || value.Contains("\"") || value.Contains("\n") || value.Contains("\r"))
            {
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            }

            return value;
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class RelayCommand : ICommand
    {
        private readonly Action<object> _execute;
        private readonly Predicate<object> _canExecute;

        public RelayCommand(Action<object> execute, Predicate<object> canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public bool CanExecute(object parameter) => _canExecute?.Invoke(parameter) ?? true;

        public void Execute(object parameter) => _execute(parameter);

        public event EventHandler CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }
    }
}
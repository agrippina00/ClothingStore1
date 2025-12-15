using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Formatters.Binary;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Курсовая_Покупки_в_магазине_одежды_.Models;
using Курсовая_Покупки_в_магазине_одежды_.Services;
using Курсовая_Покупки_в_магазине_одежды_.Views;

namespace Курсовая_Покупки_в_магазине_одежды_.Views
{
    public partial class GuestWindow : Window
    {
        private ProductService _productService;
        private ObservableCollection<Product> _products;
        private ObservableCollection<CartItem> _cartItems;
        private bool _isLoaded = false;
        private int _currentCategoryId = 0;
        private string _currentView = "catalog"; 

        private readonly string _cartFilePath;

        public class CartItem : INotifyPropertyChanged
        {
            private int _quantity;
            private decimal _price;

            public int ProductId { get; set; }
            public string Name { get; set; }
            public string Details { get; set; }
            public string Icon { get; set; }

            public int Quantity
            {
                get => _quantity;
                set
                {
                    if (_quantity != value)
                    {
                        _quantity = value;
                        OnPropertyChanged(nameof(Quantity));
                        OnPropertyChanged(nameof(TotalPrice));
                    }
                }
            }

            public decimal Price
            {
                get => _price;
                set
                {
                    if (_price != value)
                    {
                        _price = value;
                        OnPropertyChanged(nameof(Price));
                        OnPropertyChanged(nameof(TotalPrice));
                    }
                }
            }

            public decimal TotalPrice => Quantity * Price;

            public event PropertyChangedEventHandler PropertyChanged;

            protected virtual void OnPropertyChanged(string propertyName)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            }
        }

        public class CategoryInfo
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public string Icon { get; set; }
            public int ProductCount { get; set; }
            public string Color { get; set; }
        }

        public GuestWindow()
        {
            InitializeComponent();

            _cartFilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "ClothingStore", "cart_guest.dat");

            _productService = new ProductService();
            _products = new ObservableCollection<Product>();
            _cartItems = new ObservableCollection<CartItem>();

            CartItemsControl.ItemsSource = _cartItems;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            _isLoaded = true;

            LoadCartFromFile();

            LoadCategories();

            LoadProducts();

            UpdateCartDisplay();

            SwitchView("catalog");
        }

        private void SaveCartToFile()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_cartFilePath));

                var cartData = _cartItems.Select(item => new
                {
                    item.ProductId,
                    item.Name,
                    item.Details,
                    item.Icon,
                    item.Quantity,
                    item.Price
                }).ToList();

                using (FileStream fs = new FileStream(_cartFilePath, FileMode.Create))
                {
                    BinaryFormatter formatter = new BinaryFormatter();
                    formatter.Serialize(fs, cartData);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка сохранения корзины: {ex.Message}");
            }
        }

        private void LoadCartFromFile()
        {
            try
            {
                if (File.Exists(_cartFilePath))
                {
                    using (FileStream fs = new FileStream(_cartFilePath, FileMode.Open))
                    {
                        BinaryFormatter formatter = new BinaryFormatter();
                        var cartData = formatter.Deserialize(fs) as List<dynamic>;

                        if (cartData != null)
                        {
                            _cartItems.Clear();
                            foreach (var item in cartData)
                            {
                                _cartItems.Add(new CartItem
                                {
                                    ProductId = item.ProductId,
                                    Name = item.Name,
                                    Details = item.Details,
                                    Icon = item.Icon,
                                    Quantity = item.Quantity,
                                    Price = item.Price
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка загрузки корзины: {ex.Message}");
            }
        }

        private void SwitchView(string viewName)
        {
            _currentView = viewName;

            MenuCatalogBtn.Style = (Style)FindResource("iOSMenuItem");
            MenuCartBtn.Style = (Style)FindResource("iOSMenuItem");
            MenuAboutBtn.Style = (Style)FindResource("iOSMenuItem");

            CatalogView.Visibility = Visibility.Collapsed;
            CartView.Visibility = Visibility.Collapsed;
            AboutView.Visibility = Visibility.Collapsed;

            switch (viewName)
            {
                case "catalog":
                    CatalogView.Visibility = Visibility.Visible;
                    MenuCatalogBtn.Style = (Style)FindResource("iOSMenuItemSelected");
                    LoadProducts();
                    break;

                case "cart":
                    CartView.Visibility = Visibility.Visible;
                    MenuCartBtn.Style = (Style)FindResource("iOSMenuItemSelected");
                    UpdateCartDisplay();
                    break;

                case "about":
                    AboutView.Visibility = Visibility.Visible;
                    MenuAboutBtn.Style = (Style)FindResource("iOSMenuItemSelected");
                    break;
            }
        }

        private void MenuButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button)
            {
                switch (button.Name)
                {
                    case "MenuCatalogBtn":
                        SwitchView("catalog");
                        break;
                    case "MenuCartBtn":
                        SwitchView("cart");
                        break;
                    case "MenuAboutBtn":
                        SwitchView("about");
                        break;
                }
            }
        }

        private void UpdateCartDisplay()
        {
            var totalItems = _cartItems.Sum(item => item.Quantity);
            var totalAmount = _cartItems.Sum(item => item.TotalPrice);

            Dispatcher.Invoke(() =>
            {
                CartStatusText.Text = $"Товаров в корзине: {totalItems}";
                CartTotalAmountText.Text = $"{totalAmount:N0} ₽";

                CheckoutBtn.Style = (Style)FindResource("iOSOrderButtonInactive");
                CheckoutBtn.IsEnabled = false;
            });
        }

        private void LoadCategories()
        {
            try
            {
                if (CategoriesPanel == null) return;

                var mainCategories = new List<CategoryInfo>
                {
                    new CategoryInfo { Id = 0, Name = "👕 Все товары", Icon = "👕", ProductCount = 0, Color = "#007AFF" },
                    new CategoryInfo { Id = 1, Name = "👚 Женская одежда", Icon = "👚", ProductCount = 0, Color = "#FF3B30" },
                    new CategoryInfo { Id = 2, Name = "👔 Мужская одежда", Icon = "👔", ProductCount = 0, Color = "#34C759" },
                    new CategoryInfo { Id = 3, Name = "👶 Детская одежда", Icon = "👶", ProductCount = 0, Color = "#FF9500" },
                    new CategoryInfo { Id = 4, Name = "🧥 Верхняя одежда", Icon = "🧥", ProductCount = 0, Color = "#AF52DE" },
                    new CategoryInfo { Id = 5, Name = "👜 Аксессуары", Icon = "👜", ProductCount = 0, Color = "#5AC8FA" },
                    new CategoryInfo { Id = 6, Name = "👟 Обувь", Icon = "👟", ProductCount = 0, Color = "#FF3B30" }
                };

                var allProducts = _productService.GetAllProducts();
                var availableProducts = allProducts.Where(p => p.Stock > 0).ToList();

                foreach (var category in mainCategories)
                {
                    if (category.Id == 0)
                    {
                        category.ProductCount = availableProducts.Count;
                    }
                    else if (category.Id == 1) 
                    {
                        category.ProductCount = availableProducts.Count(p =>
                            p.Gender?.ToLower().Contains("female") == true ||
                            p.Gender?.ToLower().Contains("жен") == true ||
                            p.Name?.ToLower().Contains("жен") == true);
                    }
                    else if (category.Id == 2) 
                    {
                        category.ProductCount = availableProducts.Count(p =>
                            p.Gender?.ToLower().Contains("male") == true ||
                            p.Gender?.ToLower().Contains("муж") == true ||
                            p.Name?.ToLower().Contains("муж") == true);
                    }
                    else if (category.Id == 3) 
                    {
                        category.ProductCount = availableProducts.Count(p =>
                            p.Gender?.ToLower().Contains("kids") == true ||
                            p.Gender?.ToLower().Contains("дет") == true ||
                            p.Name?.ToLower().Contains("дет") == true);
                    }
                    else if (category.Id == 4) 
                    {
                        category.ProductCount = availableProducts.Count(p =>
                            p.Name?.ToLower().Contains("курт") == true ||
                            p.Name?.ToLower().Contains("пальто") == true ||
                            p.Name?.ToLower().Contains("пуховик") == true ||
                            p.Name?.ToLower().Contains("зимн") == true);
                    }
                    else if (category.Id == 5) 
                    {
                        category.ProductCount = availableProducts.Count(p =>
                            p.Name?.ToLower().Contains("сумк") == true ||
                            p.Name?.ToLower().Contains("рем") == true ||
                            p.Name?.ToLower().Contains("перчат") == true ||
                            p.Name?.ToLower().Contains("шарф") == true);
                    }
                    else if (category.Id == 6) 
                    {
                        category.ProductCount = availableProducts.Count(p =>
                            p.Name?.ToLower().Contains("обув") == true ||
                            p.Name?.ToLower().Contains("туфл") == true ||
                            p.Name?.ToLower().Contains("кроссов") == true);
                    }
                }

                if (CategoriesPanel is StackPanel categoriesStackPanel)
                {
                    categoriesStackPanel.Children.Clear();

                    foreach (var category in mainCategories)
                    {
                        var card = CreateCategoryCard(category);
                        categoriesStackPanel.Children.Add(card);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки категорий: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private Border CreateCategoryCard(CategoryInfo category)
        {
            var card = new Border
            {
                Style = (Style)FindResource("iOSProductCard"),
                Margin = new Thickness(0, 0, 0, 8),
                Tag = category.Id,
                Cursor = Cursors.Hand
            };

            card.MouseDown += (s, e) => CategoryCard_MouseDown(category.Id, category.Name);

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) });

            var iconBorder = new Border
            {
                Width = 32,
                Height = 32,
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(category.Color)),
                CornerRadius = new CornerRadius(8),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            };

            var iconText = new TextBlock
            {
                Text = category.Icon,
                FontSize = 16,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = Brushes.White
            };
            iconBorder.Child = iconText;
            Grid.SetColumn(iconBorder, 0);

            var nameText = new TextBlock
            {
                Text = category.Name,
                FontSize = 16,
                FontWeight = FontWeights.Medium,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 0, 0)
            };
            Grid.SetColumn(nameText, 1);

            var countText = new TextBlock
            {
                Text = category.ProductCount.ToString(),
                FontSize = 14,
                Foreground = new SolidColorBrush(Color.FromArgb(255, 142, 142, 147)),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            Grid.SetColumn(countText, 2);

            grid.Children.Add(iconBorder);
            grid.Children.Add(nameText);
            grid.Children.Add(countText);

            card.Child = grid;
            return card;
        }

        private void CategoryCard_MouseDown(int categoryId, string categoryName)
        {
            _currentCategoryId = categoryId;
            CategoryTitle.Text = categoryName;
            LoadProducts();
        }

        private void LoadProducts()
        {
            try
            {
                if (!_isLoaded) return;

                _products.Clear();
                var allProducts = _productService.GetAllProducts();
                var filteredProducts = allProducts.Where(p => p.Stock > 0).ToList();

                if (_currentCategoryId > 0)
                {
                    filteredProducts = FilterProductsByCategory(filteredProducts, _currentCategoryId);
                }

                filteredProducts = FilterByPrice(filteredProducts);

                filteredProducts = FilterBySize(filteredProducts);

                filteredProducts = FilterByColor(filteredProducts);

                filteredProducts = SortProducts(filteredProducts);

                if (!string.IsNullOrEmpty(SearchBox.Text) && SearchBox.Text != "Артикул или название...")
                {
                    string searchText = SearchBox.Text.Trim().ToLower();
                    filteredProducts = filteredProducts.Where(p =>
                        (!string.IsNullOrEmpty(p.Name) && p.Name.ToLower().Contains(searchText)) ||
                        (!string.IsNullOrEmpty(p.SKU) && p.SKU.ToLower().Contains(searchText)) ||
                        (!string.IsNullOrEmpty(p.Brand) && p.Brand.ToLower().Contains(searchText))).ToList();
                }

                foreach (var product in filteredProducts)
                {
                    _products.Add(product);
                }

                Dispatcher.BeginInvoke(new Action(() =>
                {
                    DisplayProducts();
                    ProductsCountText.Text = $"Найдено {_products.Count} товаров";
                }), System.Windows.Threading.DispatcherPriority.Render);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки товаров: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private List<Product> FilterProductsByCategory(List<Product> products, int categoryId)
        {
            switch (categoryId)
            {
                case 1:
                    return products.Where(p =>
                        p.Gender?.ToLower().Contains("female") == true ||
                        p.Gender?.ToLower().Contains("жен") == true ||
                        p.Name?.ToLower().Contains("жен") == true).ToList();
                case 2: 
                    return products.Where(p =>
                        p.Gender?.ToLower().Contains("male") == true ||
                        p.Gender?.ToLower().Contains("муж") == true ||
                        p.Name?.ToLower().Contains("муж") == true).ToList();
                case 3: 
                    return products.Where(p =>
                        p.Gender?.ToLower().Contains("kids") == true ||
                        p.Gender?.ToLower().Contains("дет") == true ||
                        p.Name?.ToLower().Contains("дет") == true).ToList();
                case 4: 
                    return products.Where(p =>
                        p.Name?.ToLower().Contains("курт") == true ||
                        p.Name?.ToLower().Contains("пальто") == true ||
                        p.Name?.ToLower().Contains("пуховик") == true ||
                        p.Name?.ToLower().Contains("зимн") == true).ToList();
                case 5: 
                    return products.Where(p =>
                        p.Name?.ToLower().Contains("сумк") == true ||
                        p.Name?.ToLower().Contains("рем") == true ||
                        p.Name?.ToLower().Contains("перчат") == true ||
                        p.Name?.ToLower().Contains("шарф") == true ||
                        p.Name?.ToLower().Contains("шапк") == true).ToList();
                case 6: 
                    return products.Where(p =>
                        p.Name?.ToLower().Contains("обув") == true ||
                        p.Name?.ToLower().Contains("туфл") == true ||
                        p.Name?.ToLower().Contains("кроссов") == true).ToList();
                default:
                    return products;
            }
        }

        private List<Product> FilterByPrice(List<Product> products)
        {
            decimal minPrice = 0, maxPrice = 100000;

            if (decimal.TryParse(PriceMinBox.Text, out decimal min) && min >= 0)
                minPrice = min;

            if (decimal.TryParse(PriceMaxBox.Text, out decimal max) && max >= minPrice)
                maxPrice = max;

            return products.Where(p => p.Price >= minPrice && p.Price <= maxPrice).ToList();
        }

        private List<Product> FilterBySize(List<Product> products)
        {
            var selectedSizes = new List<string>();

            if (SizeSFilter.IsChecked == true) selectedSizes.Add("S");
            if (SizeMFilter.IsChecked == true) selectedSizes.Add("M");
            if (SizeLFilter.IsChecked == true) selectedSizes.Add("L");
            if (SizeXLFilter.IsChecked == true) selectedSizes.Add("XL");

            if (selectedSizes.Count == 0) return products;

            return products.Where(p =>
                !string.IsNullOrEmpty(p.Size) &&
                selectedSizes.Contains(p.Size)).ToList();
        }

        private List<Product> FilterByColor(List<Product> products)
        {
            var selectedColors = new List<string>();

            if (ColorBlackFilter.IsChecked == true) selectedColors.Add("черн");
            if (ColorWhiteFilter.IsChecked == true) selectedColors.Add("бел");
            if (ColorBlueFilter.IsChecked == true) selectedColors.Add("син");
            if (ColorRedFilter.IsChecked == true) selectedColors.Add("красн");

            if (selectedColors.Count == 0) return products;

            return products.Where(p =>
                !string.IsNullOrEmpty(p.Color) &&
                selectedColors.Any(c => p.Color.ToLower().Contains(c))).ToList();
        }

        private List<Product> SortProducts(List<Product> products)
        {
            if (SortComboBoxFilter.SelectedItem is ComboBoxItem selectedItem)
            {
                switch (selectedItem.Content.ToString())
                {
                    case "По названию (А-Я)":
                        return products.OrderBy(p => p.Name).ToList();
                    case "По названию (Я-А)":
                        return products.OrderByDescending(p => p.Name).ToList();
                    case "По возрастанию цены":
                        return products.OrderBy(p => p.Price).ToList();
                    case "По убыванию цены":
                        return products.OrderByDescending(p => p.Price).ToList();
                    default: 
                        return products.OrderByDescending(p => p.Rating ?? 0).ToList();
                }
            }
            return products.OrderByDescending(p => p.Rating ?? 0).ToList();
        }

        private void DisplayProducts()
        {
            try
            {
                if (ProductsPanel == null || !(ProductsPanel is WrapPanel productsWrapPanel)) return;

                productsWrapPanel.Children.Clear();

                foreach (var product in _products)
                {
                    var card = CreateProductCard(product);
                    productsWrapPanel.Children.Add(card);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка в DisplayProducts: {ex.Message}");
            }
        }

        private Border CreateProductCard(Product product)
        {
            var card = new Border
            {
                Style = (Style)FindResource("iOSProductCard"),
                Width = 200,
                Height = 320,
                Margin = new Thickness(8),
                Cursor = Cursors.Hand,
                Tag = product
            };

            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(140) });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(40) });

            var imageBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(20, 0, 122, 255)),
                CornerRadius = new CornerRadius(8),
                Margin = new Thickness(0, 0, 0, 8)
            };

            var iconText = new TextBlock
            {
                Text = GetProductIcon(product),
                FontSize = 48,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            imageBorder.Child = iconText;
            Grid.SetRow(imageBorder, 0);

            var infoPanel = new StackPanel();
            Grid.SetRow(infoPanel, 1);

            var nameText = new TextBlock
            {
                Text = product.Name,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap,
                MaxHeight = 40,
                Margin = new Thickness(0, 0, 0, 4)
            };

            var detailsText = new TextBlock
            {
                Text = GetProductDetails(product),
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromArgb(255, 142, 142, 147)),
                TextWrapping = TextWrapping.Wrap,
                MaxHeight = 40,
                Margin = new Thickness(0, 0, 0, 4)
            };

            var stockText = new TextBlock
            {
                Text = product.Stock <= 5 ? $"Осталось: {product.Stock} шт." : "В наличии",
                FontSize = 11,
                Foreground = product.Stock <= 5 ?
                    new SolidColorBrush(Color.FromArgb(255, 255, 59, 48)) :
                    new SolidColorBrush(Color.FromArgb(255, 76, 217, 100))
            };

            infoPanel.Children.Add(nameText);
            infoPanel.Children.Add(detailsText);
            infoPanel.Children.Add(stockText);

            var bottomPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetRow(bottomPanel, 2);

            var priceText = new TextBlock
            {
                Text = $"{product.Price:N0} ₽",
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromArgb(255, 0, 122, 255)),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            };

            var existingItem = _cartItems.FirstOrDefault(item => item.ProductId == product.Id);
            var buttonContent = existingItem != null ? $"В корзине ({existingItem.Quantity})" : "В корзину";

            var addButton = new Button
            {
                Content = buttonContent,
                Style = existingItem != null ? (Style)FindResource("iOSAddToCartButton") : (Style)FindResource("iOSAddToCartButtonDisabled"),
                Height = 36,
                Padding = new Thickness(12, 0, 12, 0),
                FontSize = 14,
                Tag = product.Id,
                Cursor = existingItem != null ? Cursors.Hand : Cursors.Arrow,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            addButton.Click += AddToCartButton_Click;

            bottomPanel.Children.Add(priceText);
            bottomPanel.Children.Add(addButton);

            grid.Children.Add(imageBorder);
            grid.Children.Add(infoPanel);
            grid.Children.Add(bottomPanel);

            card.Child = grid;
            return card;
        }

        private void AddToCartButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag != null)
            {
                int productId;
                if (int.TryParse(button.Tag.ToString(), out productId))
                {
                    AddToCart(productId);
                }
            }
        }

        private void AddToCart(int productId)
        {
            var product = _products.FirstOrDefault(p => p.Id == productId);
            if (product == null || product.Stock <= 0) return;

            var existingItem = _cartItems.FirstOrDefault(item => item.ProductId == productId);

            if (existingItem != null)
            {
                if (existingItem.Quantity < product.Stock)
                {
                    existingItem.Quantity++;
                }
                else
                {
                    MessageBox.Show("Недостаточно товара на складе!", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }
            else
            {
                var cartItem = new CartItem
                {
                    ProductId = product.Id,
                    Name = product.Name,
                    Details = $"{product.Size ?? "Размер: -"} • {product.Color ?? "Цвет: -"}",
                    Quantity = 1,
                    Price = product.Price,
                    Icon = GetProductIcon(product)
                };
                _cartItems.Add(cartItem);
            }

            SaveCartToFile();

            UpdateCartDisplay();
            LoadProducts();
        }

        private void RemoveFromCart_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag != null)
            {
                int productId;
                if (int.TryParse(button.Tag.ToString(), out productId))
                {
                    var item = _cartItems.FirstOrDefault(i => i.ProductId == productId);
                    if (item != null)
                    {
                        _cartItems.Remove(item);
                        SaveCartToFile();
                        UpdateCartDisplay();
                        LoadProducts();
                    }
                }
            }
        }

        private void IncreaseQuantity_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag != null)
            {
                int productId;
                if (int.TryParse(button.Tag.ToString(), out productId))
                {
                    var item = _cartItems.FirstOrDefault(i => i.ProductId == productId);
                    if (item != null)
                    {
                        var product = _products.FirstOrDefault(p => p.Id == productId);
                        if (product != null && item.Quantity < product.Stock)
                        {
                            item.Quantity++;
                            SaveCartToFile();
                            UpdateCartDisplay();
                        }
                        else
                        {
                            MessageBox.Show("Недостаточно товара на складе!", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                        }
                    }
                }
            }
        }

        private void DecreaseQuantity_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag != null)
            {
                int productId;
                if (int.TryParse(button.Tag.ToString(), out productId))
                {
                    var item = _cartItems.FirstOrDefault(i => i.ProductId == productId);
                    if (item != null)
                    {
                        if (item.Quantity > 1)
                        {
                            item.Quantity--;
                        }
                        else
                        {
                            _cartItems.Remove(item);
                        }
                        SaveCartToFile();
                        UpdateCartDisplay();
                        LoadProducts();
                    }
                }
            }
        }

        private void ClearCartBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_cartItems.Count > 0)
            {
                var result = MessageBox.Show("Очистить корзину?", "Подтверждение",
                    MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    _cartItems.Clear();
                    SaveCartToFile();
                    UpdateCartDisplay();
                    LoadProducts();

                    if (_currentView == "cart")
                    {
                        SwitchView("catalog");
                    }
                }
            }
        }

        private void CheckoutBtn_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Для оформления заказа необходимо войти в систему.\n\nНажмите кнопку 'Войти / Зарегистрироваться' в верхнем правом углу.",
                "Требуется авторизация",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        private void LoginRegisterBtn_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Window
            {
                Title = "Авторизация",
                Width = 400,
                Height = 400,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                ResizeMode = ResizeMode.NoResize
            };

            var border = new Border
            {
                Background = Brushes.White,
                CornerRadius = new CornerRadius(16),
                Margin = new Thickness(20)
            };

            border.Effect = new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 20,
                Opacity = 0.3,
                ShadowDepth = 0
            };

            var stack = new StackPanel
            {
                Margin = new Thickness(30)
            };

            var titlePanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 20)
            };

            titlePanel.Children.Add(new TextBlock
            {
                Text = "🔑",
                FontSize = 32,
                Margin = new Thickness(0, 0, 10, 0)
            });

            titlePanel.Children.Add(new TextBlock
            {
                Text = "Добро пожаловать!",
                FontSize = 20,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            });

            stack.Children.Add(titlePanel);

            stack.Children.Add(new TextBlock
            {
                Text = "Выберите действие:",
                FontSize = 16,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 30)
            });

            var loginBtn = CreateActionButton("Войти в аккаунт", "#007AFF", "🔐");
            loginBtn.Click += (s, args) =>
            {
                dialog.DialogResult = true;
                dialog.Tag = "login";
                dialog.Close();
            };
            stack.Children.Add(loginBtn);

            var registerBtn = CreateActionButton("Создать аккаунт", "#34C759", "📝");
            registerBtn.Click += (s, args) =>
            {
                dialog.DialogResult = true;
                dialog.Tag = "register";
                dialog.Close();
            };
            stack.Children.Add(registerBtn);

            var cancelBtn = new Button
            {
                Content = "Отмена",
                Height = 40,
                Margin = new Thickness(0, 20, 0, 0),
                Background = new SolidColorBrush(Color.FromRgb(242, 242, 247)),
                Foreground = new SolidColorBrush(Color.FromRgb(255, 59, 48)),
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };
            cancelBtn.Click += (s, args) =>
            {
                dialog.DialogResult = false;
                dialog.Close();
            };
            stack.Children.Add(cancelBtn);

            border.Child = stack;
            dialog.Content = border;

            var result = dialog.ShowDialog();

            if (result == true)
            {
                string choice = dialog.Tag?.ToString();
                switch (choice)
                {
                    case "login":
                        OpenLoginWindow();
                        break;
                    case "register":
                        OpenRegistrationWindow();
                        break;
                }
            }
        }

        private Button CreateActionButton(string text, string colorHex, string emoji)
        {
            var button = new Button
            {
                Content = $"{emoji} {text}",
                Height = 50,
                Margin = new Thickness(0, 0, 0, 10),
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(colorHex)),
                Foreground = Brushes.White,
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand,
                Tag = colorHex
            };

            button.MouseEnter += (s, e) =>
            {
                var color = (Color)ColorConverter.ConvertFromString(colorHex);
                button.Background = new SolidColorBrush(Color.FromArgb(color.A,
                    (byte)(color.R * 0.8), (byte)(color.G * 0.8), (byte)(color.B * 0.8)));
            };

            button.MouseLeave += (s, e) =>
            {
                button.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(colorHex));
            };

            return button;
        }

        private void OpenLoginWindow()
        {
            try
            {

                var loginWindow = new LoginWindow();

                SaveCartToFile();

                loginWindow.WindowStartupLocation = WindowStartupLocation.CenterScreen;
                loginWindow.Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка открытия окна входа: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OpenRegistrationWindow()
        {
            var registrationWindow = new RegistrationWindow();
            
            registrationWindow.Owner = this;
            registrationWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            
            SaveCartToFile();
            
            registrationWindow.ShowDialog();
            
            if (registrationWindow.DialogResult == true)
            {

                this.Close();
            }
        }

        private void TransferGuestCartToUser(int userId)
        {
            try
            {
                string userCartFilePath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "ClothingStore", $"cart_{userId}.dat");
                
                if (File.Exists(_cartFilePath))
                {
                    File.Copy(_cartFilePath, userCartFilePath, true);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка переноса корзины: {ex.Message}");
            }
        }


        private void PriceFilter_TextChanged(object sender, TextChangedEventArgs e)
        {
            LoadProducts();
        }

        private void SizeFilter_Changed(object sender, RoutedEventArgs e)
        {
            LoadProducts();
        }

        private void ColorFilter_Changed(object sender, RoutedEventArgs e)
        {
            LoadProducts();
        }

        private void SortComboBoxFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isLoaded)
                LoadProducts();
        }

        private void ResetFiltersBtn_Click(object sender, RoutedEventArgs e)
        {
            PriceMinBox.Text = "0";
            PriceMaxBox.Text = "100000";

            SizeSFilter.IsChecked = false;
            SizeMFilter.IsChecked = false;
            SizeLFilter.IsChecked = false;
            SizeXLFilter.IsChecked = false;

            ColorBlackFilter.IsChecked = false;
            ColorWhiteFilter.IsChecked = false;
            ColorBlueFilter.IsChecked = false;
            ColorRedFilter.IsChecked = false;

            SortComboBoxFilter.SelectedIndex = 0;

            LoadProducts();
        }

        private void SearchBox_GotFocus(object sender, RoutedEventArgs e)
        {
            if (SearchBox.Text == "Артикул или название...")
            {
                SearchBox.Text = "";
                SearchBox.Foreground = new SolidColorBrush(Colors.Black);
            }
        }

        private void SearchBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(SearchBox.Text))
            {
                SearchBox.Text = "Артикул или название...";
                SearchBox.Foreground = new SolidColorBrush(Color.FromArgb(255, 199, 199, 204));
            }
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            LoadProducts();
        }

        private string GetProductIcon(Product product)
        {
            string name = product.Name?.ToLower() ?? "";

            if (name.Contains("рубаш")) return "👔";
            if (name.Contains("брюк") || name.Contains("джинс")) return "👖";
            if (name.Contains("плать")) return "👗";
            if (name.Contains("юбк")) return "👗";
            if (name.Contains("блуз")) return "👚";
            if (name.Contains("футбол")) return "👕";
            if (name.Contains("пиджак")) return "🤵";
            if (name.Contains("куртк") || name.Contains("пальто") || name.Contains("пуховик")) return "🧥";
            if (name.Contains("свитер")) return "🧶";
            if (name.Contains("шорт")) return "🩳";
            if (name.Contains("сумк")) return "👜";
            if (name.Contains("рем")) return "🧳";
            if (name.Contains("перчат")) return "🧤";
            if (name.Contains("шарф")) return "🧣";
            if (name.Contains("шапк")) return "🧢";
            if (name.Contains("обув")) return "👟";
            if (name.Contains("туфл")) return "👞";
            if (name.Contains("кроссов")) return "👟";

            return "👕";
        }

        private string GetProductDetails(Product product)
        {
            var details = new List<string>();

            if (!string.IsNullOrEmpty(product.Size))
                details.Add($"📏 {product.Size}");

            if (!string.IsNullOrEmpty(product.Color))
                details.Add($"🎨 {product.Color}");

            if (!string.IsNullOrEmpty(product.Brand))
                details.Add($"🏷️ {product.Brand}");

            if (details.Count > 0)
                return string.Join(" • ", details.Take(2));

            return "Без дополнительных деталей";
        }

        private void MinimizeBtn_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        private void CloseBtn_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Вы уверены, что хотите выйти?", "Выход",
                                        MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                SaveCartToFile();
                this.Close();
            }
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            this.DragMove();
        }
    }
}
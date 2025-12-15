using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Formatters.Binary;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Курсовая_Покупки_в_магазине_одежды_.Models;
using Курсовая_Покупки_в_магазине_одежды_.Services;

namespace Курсовая_Покупки_в_магазине_одежды_.Views
{
    public partial class ClientWindow : Window
    {
        private ProductService _productService;
        private ObservableCollection<Product> _products;
        private ObservableCollection<CartItem> _cartItems;
        private User _currentUser = null;
        private bool _isLoaded = false;
        private int _currentCategoryId = 0;
        private string _currentView = "catalog";

        private readonly string _connectionString = "Data Source=.\\SQLEXPRESS;Initial Catalog=ClothingStoreDB;Integrated Security=True;TrustServerCertificate=True;";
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

        public class OrderInfo
        {
            public int Id { get; set; }
            public string OrderNumber { get; set; }
            public DateTime OrderDate { get; set; }
            public decimal TotalAmount { get; set; }
            public string Status { get; set; }
            public int ItemsCount { get; set; }
            public List<OrderItemInfo> Items { get; set; } = new List<OrderItemInfo>();
        }

        public class OrderItemInfo
        {
            public string ProductName { get; set; }
            public int Quantity { get; set; }
            public decimal Price { get; set; }
            public string Size { get; set; }
            public string Color { get; set; }
        }

        public ClientWindow(User currentUser)
        {
            InitializeComponent();
            _currentUser = currentUser;

            _cartFilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "ClothingStore", $"cart_{_currentUser.Id}.dat");

            _productService = new ProductService();
            _products = new ObservableCollection<Product>();
            _cartItems = new ObservableCollection<CartItem>();

            CartItemsControl.ItemsSource = _cartItems;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            _isLoaded = true;

            UpdateUserInfo();

            LoadCartFromFile();

            LoadCategories();

            LoadProducts();

            UpdateCartDisplay();

            SwitchView("catalog");
        }

        private void UpdateUserInfo()
        {
            if (_currentUser != null)
            {
                Dispatcher.Invoke(() =>
                {
                    ClientName.Text = _currentUser.FullName ?? "Гость";
                    ClientStatus.Text = "Покупатель";
                });
            }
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
            MenuOrdersBtn.Style = (Style)FindResource("iOSMenuItem");
            MenuAboutBtn.Style = (Style)FindResource("iOSMenuItem");

            CatalogView.Visibility = Visibility.Collapsed;
            CartView.Visibility = Visibility.Collapsed;
            OrdersView.Visibility = Visibility.Collapsed;
            AboutView.Visibility = Visibility.Collapsed;

            switch (viewName)
            {
                case "catalog":
                    CatalogView.Visibility = Visibility.Visible;
                    MenuCatalogBtn.Style = (Style)FindResource("iOSMenuItemSelected");
                    CreateOrderBtn.Visibility = _cartItems.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
                    LoadProducts();
                    break;

                case "cart":
                    CartView.Visibility = Visibility.Visible;
                    MenuCartBtn.Style = (Style)FindResource("iOSMenuItemSelected");
                    UpdateCartDisplay();
                    break;

                case "orders":
                    OrdersView.Visibility = Visibility.Visible;
                    MenuOrdersBtn.Style = (Style)FindResource("iOSMenuItemSelected");
                    LoadPurchaseHistory();
                    break;

                case "about":
                    AboutView.Visibility = Visibility.Visible;
                    MenuAboutBtn.Style = (Style)FindResource("iOSMenuItemSelected");
                    break;
            }

            UpdateCartBadge();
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
                    case "MenuOrdersBtn":
                        SwitchView("orders");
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

                if (totalItems > 0)
                {
                    CheckoutBtn.Style = (Style)FindResource("iOSOrderButton");
                    CheckoutBtn.IsEnabled = true;
                }
                else
                {
                    CheckoutBtn.Style = (Style)FindResource("iOSOrderButtonInactive");
                    CheckoutBtn.IsEnabled = false;
                }

                if (CreateOrderBtn.IsVisible)
                {
                    if (totalItems > 0)
                    {
                        CreateOrderBtn.Style = (Style)FindResource("iOSOrderButton");
                        CreateOrderBtn.IsEnabled = true;
                    }
                    else
                    {
                        CreateOrderBtn.Style = (Style)FindResource("iOSOrderButtonInactive");
                        CreateOrderBtn.IsEnabled = false;
                    }
                }
            });
        }

        private void UpdateCartBadge()
        {
            var totalItems = _cartItems.Sum(item => item.Quantity);
            var totalAmount = _cartItems.Sum(item => item.TotalPrice);

            Dispatcher.Invoke(() =>
            {
                if (totalItems > 0)
                {
                    CartInfoBadge.Visibility = Visibility.Visible;
                    CartTotalItems.Text = totalItems.ToString();
                    CartTotalPrice.Text = $"{totalAmount:N0} ₽";
                }
                else
                {
                    CartInfoBadge.Visibility = Visibility.Collapsed;
                }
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
                    UpdateCartBadge();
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
                Style = (Style)FindResource("iOSAddToCartButton"),
                Height = 36,
                Padding = new Thickness(12, 0, 12, 0),
                FontSize = 14,
                Tag = product.Id,
                Cursor = Cursors.Hand,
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
            UpdateCartBadge();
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
                        UpdateCartBadge();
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
                            UpdateCartBadge();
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
                        UpdateCartBadge();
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
                    UpdateCartBadge();
                    LoadProducts();

                    if (_currentView == "cart")
                    {
                        SwitchView("catalog");
                    }
                }
            }
        }

        private bool CheckStockAvailability()
        {
            foreach (var item in _cartItems)
            {
                var product = _products.FirstOrDefault(p => p.Id == item.ProductId);
                if (product == null || product.Stock < item.Quantity)
                {
                    MessageBox.Show($"Недостаточно товара: {product?.Name ?? "Неизвестный товар"}. В наличии: {product?.Stock ?? 0}",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }
            }
            return true;
        }

        private void CreateOrderBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_cartItems.Count == 0)
            {
                MessageBox.Show("Добавьте товары в корзину", "Корзина пуста",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!CheckStockAvailability())
            {
                return;
            }

            var totalAmount = _cartItems.Sum(item => item.TotalPrice);
            var totalItems = _cartItems.Sum(item => item.Quantity);

            var result = MessageBox.Show(
                $"Оформить заказ на сумму: {totalAmount:N0} ₽?\n\n" +
                $"Товаров: {totalItems}",
                "Подтверждение заказа",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                int orderId = SaveOrderToDatabase();

                if (orderId > 0)
                {
                    MessageBox.Show($"Оплата успешна!\n\n" +
                                  $"Заказ №{orderId}\n" +
                                  $"Сумма: {totalAmount:N0} ₽\n" +
                                  $"Товаров: {totalItems}\n\n" +
                                  $"Спасибо за покупку!",
                                  "Оплата успешна",
                                  MessageBoxButton.OK,
                                  MessageBoxImage.Information);

                    _cartItems.Clear();
                    SaveCartToFile();
                    UpdateCartDisplay();
                    UpdateCartBadge();
                    LoadProducts();

                    SwitchView("orders");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при оплате: {ex.Message}", "Ошибка оплаты",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private int SaveOrderToDatabase()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    var orderItemsTable = new DataTable();
                    orderItemsTable.Columns.Add("ProductId", typeof(int));
                    orderItemsTable.Columns.Add("Quantity", typeof(int));
                    orderItemsTable.Columns.Add("Size", typeof(string));
                    orderItemsTable.Columns.Add("Color", typeof(string));

                    foreach (var item in _cartItems)
                    {
                        var product = _products.FirstOrDefault(p => p.Id == item.ProductId);
                        orderItemsTable.Rows.Add(
                            item.ProductId,
                            item.Quantity,
                            product?.Size,
                            product?.Color
                        );
                    }

                    var totalAmount = _cartItems.Sum(item => item.TotalPrice);

                    using (var command = new SqlCommand("CreateOrder", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;
                        command.Parameters.AddWithValue("@UserId", _currentUser.Id);
                        command.Parameters.AddWithValue("@TotalAmount", totalAmount);
                        command.Parameters.AddWithValue("@PaymentMethod", "Банковская карта");

                        string getAdminIdQuery = "SELECT TOP 1 Id FROM Users WHERE Role = 'Admin' AND IsActive = 1";
                        using (var adminCommand = new SqlCommand(getAdminIdQuery, connection))
                        {
                            var adminId = adminCommand.ExecuteScalar();
                            if (adminId != null && adminId != DBNull.Value)
                            {
                                command.Parameters.AddWithValue("@SellerId", Convert.ToInt32(adminId));
                            }
                            else
                            {
                                command.Parameters.AddWithValue("@SellerId", 1);
                            }
                        }

                        var tvpParam = command.Parameters.AddWithValue("@OrderItems", orderItemsTable);
                        tvpParam.SqlDbType = SqlDbType.Structured;
                        tvpParam.TypeName = "dbo.OrderItemType";

                        var orderIdParam = command.Parameters.Add("@OrderId", SqlDbType.Int);
                        orderIdParam.Direction = ParameterDirection.Output;

                        var orderNumberParam = command.Parameters.Add("@OrderNumber", SqlDbType.NVarChar, 50);
                        orderNumberParam.Direction = ParameterDirection.Output;

                        var messageParam = command.Parameters.Add("@Message", SqlDbType.NVarChar, 200);
                        messageParam.Direction = ParameterDirection.Output;

                        command.ExecuteNonQuery();


                        int orderId = Convert.ToInt32(orderIdParam.Value);
                        string orderNumber = orderNumberParam.Value?.ToString();
                        string message = messageParam.Value?.ToString();

                        if (orderId > 0)
                        {
                            return orderId;
                        }
                        else
                        {
                            throw new Exception(message ?? "Не удалось создать заказ");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Ошибка сохранения заказа: {ex.Message}", ex);
            }
        }

        private void LoadPurchaseHistory()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    var query = @"
                        SELECT o.Id, o.OrderNumber, o.OrderDate, o.TotalAmount, o.Status
                        FROM Orders o
                        WHERE o.UserId = @UserId
                        ORDER BY o.OrderDate DESC";

                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@UserId", _currentUser.Id);

                        using (var reader = command.ExecuteReader())
                        {
                            var orders = new List<OrderInfo>();

                            while (reader.Read())
                            {
                                var order = new OrderInfo
                                {
                                    Id = Convert.ToInt32(reader["Id"]),
                                    OrderNumber = reader["OrderNumber"].ToString(),
                                    OrderDate = Convert.ToDateTime(reader["OrderDate"]),
                                    TotalAmount = Convert.ToDecimal(reader["TotalAmount"]),
                                    Status = reader["Status"].ToString()
                                };

                                order.Items = LoadOrderDetails(order.Id, connection);
                                order.ItemsCount = order.Items.Sum(i => i.Quantity);

                                orders.Add(order);
                            }

                            Dispatcher.Invoke(() =>
                            {
                                DisplayOrders(orders);
                                OrdersStatusText.Text = orders.Count > 0
                                    ? $"Найдено заказов: {orders.Count}"
                                    : "У вас еще нет заказов";
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки истории покупок: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private List<OrderItemInfo> LoadOrderDetails(int orderId, SqlConnection connection)
        {
            var items = new List<OrderItemInfo>();

            var query = @"
                SELECT ProductName, Quantity, UnitPrice, Size, Color
                FROM OrderDetails
                WHERE OrderId = @OrderId";

            using (var secondConnection = new SqlConnection(_connectionString))
            {
                secondConnection.Open();

                using (var command = new SqlCommand(query, secondConnection))
                {
                    command.Parameters.AddWithValue("@OrderId", orderId);

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            items.Add(new OrderItemInfo
                            {
                                ProductName = reader["ProductName"].ToString(),
                                Quantity = Convert.ToInt32(reader["Quantity"]),
                                Price = Convert.ToDecimal(reader["UnitPrice"]),
                                Size = reader["Size"]?.ToString(),
                                Color = reader["Color"]?.ToString()
                            });
                        }
                    }
                }
            }

            return items;
        }

        private void DisplayOrders(List<OrderInfo> orders)
        {
            if (OrdersPanel == null) return;

            OrdersPanel.Children.Clear();

            if (orders.Count == 0)
            {
                var emptyText = new TextBlock
                {
                    Text = "У вас еще нет заказов. Совершите первую покупку!",
                    FontSize = 16,
                    Foreground = new SolidColorBrush(Color.FromArgb(255, 142, 142, 147)),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 100, 0, 0)
                };
                OrdersPanel.Children.Add(emptyText);
                return;
            }

            foreach (var order in orders)
            {
                var orderCard = CreateOrderCard(order);
                OrdersPanel.Children.Add(orderCard);
            }
        }

        private Border CreateOrderCard(OrderInfo order)
        {
            var card = new Border
            {
                Style = (Style)FindResource("iOSCardStyle"),
                Margin = new Thickness(0, 0, 0, 16),
                Padding = new Thickness(0)
            };

            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Верхняя часть с информацией о заказе
            var topPanel = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(20, 0, 122, 255)),
                CornerRadius = new CornerRadius(12, 12, 0, 0),
                Padding = new Thickness(16)
            };

            var topGrid = new Grid();
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var orderInfo = new StackPanel();
            var orderNumberText = new TextBlock
            {
                Text = $"Заказ №{order.OrderNumber}",
                FontSize = 18,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 4)
            };

            var orderDateText = new TextBlock
            {
                Text = $"Дата: {order.OrderDate:dd.MM.yyyy HH:mm}",
                FontSize = 14,
                Foreground = new SolidColorBrush(Color.FromArgb(255, 142, 142, 147))
            };

            orderInfo.Children.Add(orderNumberText);
            orderInfo.Children.Add(orderDateText);
            Grid.SetColumn(orderInfo, 0);

            var rightPanel = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Right
            };

            var totalAmountText = new TextBlock
            {
                Text = $"{order.TotalAmount:N0} ₽",
                FontSize = 20,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromArgb(255, 0, 122, 255))
            };

            var statusText = new TextBlock
            {
                Text = $"Статус: {order.Status}",
                FontSize = 14,
                Foreground = new SolidColorBrush(Color.FromArgb(255, 142, 142, 147)),
                HorizontalAlignment = HorizontalAlignment.Right
            };

            rightPanel.Children.Add(totalAmountText);
            rightPanel.Children.Add(statusText);
            Grid.SetColumn(rightPanel, 1);

            topGrid.Children.Add(orderInfo);
            topGrid.Children.Add(rightPanel);
            topPanel.Child = topGrid;

            Grid.SetRow(topPanel, 0);

            var bottomPanel = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(10, 0, 122, 255)),
                CornerRadius = new CornerRadius(0, 0, 12, 12),
                Padding = new Thickness(16)
            };

            var itemsStack = new StackPanel();

            var itemsCountText = new TextBlock
            {
                Text = $"Товаров: {order.ItemsCount}",
                FontSize = 14,
                FontWeight = FontWeights.Medium,
                Margin = new Thickness(0, 0, 0, 8)
            };
            itemsStack.Children.Add(itemsCountText);

            foreach (var item in order.Items.Take(3))
            {
                var itemPanel = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Margin = new Thickness(0, 0, 0, 4)
                };

                var itemNameText = new TextBlock
                {
                    Text = $"• {item.ProductName}",
                    FontSize = 14,
                    Width = 300,
                    TextWrapping = TextWrapping.Wrap
                };

                var itemDetailsText = new TextBlock
                {
                    Text = $"{item.Quantity} × {item.Price:N0} ₽ = {item.Quantity * item.Price:N0} ₽",
                    FontSize = 14,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(20, 0, 0, 0)
                };

                itemPanel.Children.Add(itemNameText);
                itemPanel.Children.Add(itemDetailsText);
                itemsStack.Children.Add(itemPanel);
            }

            if (order.Items.Count > 3)
            {
                var moreText = new TextBlock
                {
                    Text = $"... и еще {order.Items.Count - 3} товаров",
                    FontSize = 14,
                    FontStyle = FontStyles.Italic,
                    Foreground = new SolidColorBrush(Color.FromArgb(255, 142, 142, 147)),
                    Margin = new Thickness(0, 8, 0, 0)
                };
                itemsStack.Children.Add(moreText);
            }

            bottomPanel.Child = itemsStack;
            Grid.SetRow(bottomPanel, 1);

            grid.Children.Add(topPanel);
            grid.Children.Add(bottomPanel);

            card.Child = grid;
            return card;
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

        private void ProfileArea_Click(object sender, RoutedEventArgs e)
        {
            ShowProfileDialog();
        }

        private void ShowProfileDialog()
        {
            var profileDialog = new Window
            {
                Title = "Личный кабинет",
                Width = 500,
                Height = 450,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                ResizeMode = ResizeMode.NoResize,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent
            };

            var border = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(255, 255, 255, 255)),
                CornerRadius = new CornerRadius(12),
                BorderBrush = new SolidColorBrush(Color.FromArgb(255, 230, 230, 230)),
                BorderThickness = new Thickness(1),
                Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    BlurRadius = 20,
                    ShadowDepth = 0,
                    Color = Colors.Black
                }
            };

            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var titlePanel = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(255, 0, 122, 255)),
                CornerRadius = new CornerRadius(12, 12, 0, 0),
                Height = 50
            };

            var titleText = new TextBlock
            {
                Text = "Личный кабинет",
                FontSize = 20,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            titlePanel.Child = titleText;
            Grid.SetRow(titlePanel, 0);

            var closeButton = new Button
            {
                Content = "×",
                FontSize = 20,
                Width = 30,
                Height = 30,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 10, 10, 0),
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = Brushes.White,
                Cursor = Cursors.Hand,
                FontWeight = FontWeights.Bold
            };
            closeButton.Click += (s, e) => profileDialog.Close();
            Grid.SetRow(closeButton, 0);

            var statsBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(20, 0, 122, 255)),
                CornerRadius = new CornerRadius(8),
                Margin = new Thickness(20, 10, 20, 10),
                Padding = new Thickness(16, 8, 16, 8),
                HorizontalAlignment = HorizontalAlignment.Stretch
            };

            var statsPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            int totalOrders = GetUserOrderCount();
            decimal totalSpent = GetUserTotalSpent();

            var ordersStat = new Border
            {
                Width = 80,
                Height = 60,
                Background = new SolidColorBrush(Color.FromArgb(40, 0, 122, 255)),
                CornerRadius = new CornerRadius(8),
                Margin = new Thickness(5, 0, 5, 0),
                Padding = new Thickness(8)
            };

            var ordersStack = new StackPanel();
            var ordersCountText = new TextBlock
            {
                Text = totalOrders.ToString(),
                FontSize = 20,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                Foreground = new SolidColorBrush(Color.FromArgb(255, 0, 122, 255))
            };
            var ordersLabelText = new TextBlock
            {
                Text = "Заказов",
                FontSize = 12,
                HorizontalAlignment = HorizontalAlignment.Center,
                Foreground = new SolidColorBrush(Color.FromArgb(255, 142, 142, 147))
            };
            ordersStack.Children.Add(ordersCountText);
            ordersStack.Children.Add(ordersLabelText);
            ordersStat.Child = ordersStack;

            var spentStat = new Border
            {
                Width = 100,
                Height = 60,
                Background = new SolidColorBrush(Color.FromArgb(40, 76, 217, 100)),
                CornerRadius = new CornerRadius(8),
                Margin = new Thickness(5, 0, 5, 0),
                Padding = new Thickness(8)
            };

            var spentStack = new StackPanel();
            var spentAmountText = new TextBlock
            {
                Text = $"{totalSpent:N0} ₽",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                Foreground = new SolidColorBrush(Color.FromArgb(255, 76, 217, 100))
            };
            var spentLabelText = new TextBlock
            {
                Text = "Потрачено",
                FontSize = 12,
                HorizontalAlignment = HorizontalAlignment.Center,
                Foreground = new SolidColorBrush(Color.FromArgb(255, 142, 142, 147))
            };
            spentStack.Children.Add(spentAmountText);
            spentStack.Children.Add(spentLabelText);
            spentStat.Child = spentStack;

            statsPanel.Children.Add(ordersStat);
            statsPanel.Children.Add(spentStat);
            statsBorder.Child = statsPanel;
            Grid.SetRow(statsBorder, 1);

            var scrollViewer = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Margin = new Thickness(20, 0, 20, 0)
            };

            var formPanel = new StackPanel
            {
                Margin = new Thickness(0, 10, 0, 0)
            };

            var nameLabel = new TextBlock
            {
                Text = "ФИО:",
                FontSize = 14,
                FontWeight = FontWeights.Medium,
                Margin = new Thickness(0, 0, 0, 5)
            };
            var nameBox = new TextBox
            {
                Text = _currentUser.FullName ?? "",
                FontSize = 14,
                Height = 40,
                Padding = new Thickness(10, 0, 10, 0),
                Style = (Style)FindResource("iOSTextBox"),
                Tag = "name"
            };

            var emailLabel = new TextBlock
            {
                Text = "Email:",
                FontSize = 14,
                FontWeight = FontWeights.Medium,
                Margin = new Thickness(0, 10, 0, 5)
            };
            var emailBox = new TextBox
            {
                Text = _currentUser.Email ?? "",
                FontSize = 14,
                Height = 40,
                Padding = new Thickness(10, 0, 10, 0),
                Style = (Style)FindResource("iOSTextBox"),
                Tag = "email"
            };

            var phoneLabel = new TextBlock
            {
                Text = "Телефон:",
                FontSize = 14,
                FontWeight = FontWeights.Medium,
                Margin = new Thickness(0, 10, 0, 5)
            };


            var addressLabel = new TextBlock
            {
                Text = "Адрес доставки:",
                FontSize = 14,
                FontWeight = FontWeights.Medium,
                Margin = new Thickness(0, 10, 0, 5)
            };


            formPanel.Children.Add(nameLabel);
            formPanel.Children.Add(nameBox);
            formPanel.Children.Add(emailLabel);
            formPanel.Children.Add(emailBox);
            formPanel.Children.Add(phoneLabel);

            formPanel.Children.Add(addressLabel);


            scrollViewer.Content = formPanel;
            Grid.SetRow(scrollViewer, 2);

            // Кнопки
            var buttonsPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 15, 0, 20)
            };

            var saveButton = new Button
            {
                Content = "Сохранить изменения",
                Style = (Style)FindResource("iOSButton"),
                Width = 180,
                Height = 44,
                Margin = new Thickness(5, 0, 5, 0),
                Cursor = Cursors.Hand
            };
            saveButton.Click += (s, e) =>
            {
                SaveProfileChanges(nameBox.Text, emailBox.Text);
                profileDialog.Close();
            };

            var cancelButton = new Button
            {
                Content = "Отмена",
                Style = (Style)FindResource("iOSButtonSecondary"),
                Width = 100,
                Height = 44,
                Margin = new Thickness(5, 0, 5, 0),
                Cursor = Cursors.Hand
            };
            cancelButton.Click += (s, e) => profileDialog.Close();

            buttonsPanel.Children.Add(saveButton);
            buttonsPanel.Children.Add(cancelButton);
            Grid.SetRow(buttonsPanel, 3);

            grid.Children.Add(titlePanel);
            grid.Children.Add(closeButton);
            grid.Children.Add(statsBorder);
            grid.Children.Add(scrollViewer);
            grid.Children.Add(buttonsPanel);

            border.Child = grid;
            profileDialog.Content = border;
            profileDialog.ShowDialog();
        }

        private int GetUserOrderCount()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    var query = "SELECT COUNT(*) FROM Orders WHERE UserId = @UserId";
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@UserId", _currentUser.Id);
                        return Convert.ToInt32(command.ExecuteScalar());
                    }
                }
            }
            catch
            {
                return 0;
            }
        }

        private decimal GetUserTotalSpent()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    var query = "SELECT ISNULL(SUM(TotalAmount), 0) FROM Orders WHERE UserId = @UserId";
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@UserId", _currentUser.Id);
                        return Convert.ToDecimal(command.ExecuteScalar());
                    }
                }
            }
            catch
            {
                return 0;
            }
        }

        private void SaveProfileChanges(string fullName, string email)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    var query = @"
                UPDATE Users 
                SET FullName = @FullName,
                    Email = @Email,
                    Phone = @Phone,
                    Address = @Address
                WHERE Id = @UserId";

                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@UserId", _currentUser.Id);
                        command.Parameters.AddWithValue("@FullName", string.IsNullOrWhiteSpace(fullName) ? (object)DBNull.Value : fullName);
                        command.Parameters.AddWithValue("@Email", string.IsNullOrWhiteSpace(email) ? (object)DBNull.Value : email);
                      

                        int rowsAffected = command.ExecuteNonQuery();

                        if (rowsAffected > 0)
                        {
                            _currentUser.FullName = fullName;
                            _currentUser.Email = email;


                            ClientName.Text = _currentUser.FullName ?? "Гость";

                            MessageBox.Show("Данные успешно сохранены!", "Успех",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                        else
                        {
                            MessageBox.Show("Не удалось сохранить данные", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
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
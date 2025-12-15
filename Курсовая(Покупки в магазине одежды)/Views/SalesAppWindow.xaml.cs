using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Курсовая_Покупки_в_магазине_одежды_.Models;
using Курсовая_Покупки_в_магазине_одежды_.Services;

namespace Курсовая_Покупки_в_магазине_одежды_.Views
{
    public partial class SalesAppWindow : Window
    {
        private ProductService _productService;
        private UserService _userService;
        private ObservableCollection<Product> _products;
        private ObservableCollection<CategoryInfo> _categories;
        private ObservableCollection<CartItem> _cartItems;
        private List<ReceiptInfo> _allReceipts = new List<ReceiptInfo>();
        private List<ShiftInfo> _allShifts = new List<ShiftInfo>();

        private decimal _totalAmount = 0;
        private int _itemsCount = 0;
        private int _receiptNumber = 1;
        private int _currentCategoryId = 0;
        private string _currentDateFilter = "today";

        private User _currentUser = null;
        private bool _isLoaded = false;
        private ShiftInfo _currentShift = null;

        private readonly string _connectionString = "Data Source=.\\SQLEXPRESS;Initial Catalog=ClothingStoreDB;Integrated Security=True;TrustServerCertificate=True;";

        public class ShiftInfo
        {
            public int Id { get; set; }
            public int SellerId { get; set; }
            public int ShiftNumber { get; set; }
            public DateTime StartTime { get; set; }
            public DateTime? EndTime { get; set; }
            public decimal InitialCash { get; set; }
            public decimal TotalSales { get; set; }
            public int TotalOrders { get; set; }
            public string Status { get; set; }
            public string SellerName { get; set; }
        }

        public class CartItem : INotifyPropertyChanged
        {
            private int _quantity;
            private decimal _price;

            public int ProductId { get; set; }
            public string Name { get; set; }
            public string Details { get; set; }
            public string Size { get; set; }
            public string Color { get; set; }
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

        public class ReceiptInfo
        {
            public int Id { get; set; }
            public string OrderNumber { get; set; }
            public DateTime OrderDate { get; set; }
            public decimal TotalAmount { get; set; }
            public string PaymentMethod { get; set; }
            public string Status { get; set; }
            public string SellerName { get; set; }
            public int ItemsCount { get; set; }
            public int ShiftNumber { get; set; }
            public List<ReceiptItemInfo> Items { get; set; } = new List<ReceiptItemInfo>();
        }

        public class ReceiptItemInfo
        {
            public string ProductName { get; set; }
            public int Quantity { get; set; }
            public decimal Price { get; set; }
            public decimal TotalPrice => Quantity * Price;
        }

        public SalesAppWindow(User currentUser)
        {
            InitializeComponent();
            _currentUser = currentUser;

            _productService = new ProductService();
            _userService = new UserService();
            _products = new ObservableCollection<Product>();
            _categories = new ObservableCollection<CategoryInfo>();
            _cartItems = new ObservableCollection<CartItem>();

            CartItemsControl.ItemsSource = _cartItems;

            this.Closing += Window_Closing;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            _isLoaded = true;

            if (_currentUser == null || _currentUser.Id <= 0)
            {
                MessageBox.Show("Ошибка авторизации. Пользователь не найден.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                this.Close();
                return;
            }

            UpdateSellerInfo();
            StartNewShift();
            LoadCategories();
            ShowProductsSection();

            Dispatcher.BeginInvoke(new Action(() =>
            {
                LoadProducts();
            }), System.Windows.Threading.DispatcherPriority.Loaded);
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            try
            {
                if (_currentShift != null && _currentShift.Status == "Active")
                {
                    Console.WriteLine($"Смена сохранена: ID={_currentShift.Id}, Номер={_currentShift.ShiftNumber}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка сохранения состояния смены: {ex.Message}");
            }
        }

        private void StartNewShift()
        {
            try
            {
                _currentShift = GetActiveShift();

                if (_currentShift == null)
                {
                    var lastShift = GetLastShiftToday();
                    if (lastShift != null && MessageBox.Show(
                        $"Найдена предыдущая смена №{lastShift.ShiftNumber} от {lastShift.StartTime:HH:mm}\nПродолжить работу в ней?",
                        "Продолжить смену",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question) == MessageBoxResult.Yes)
                    {
                        _currentShift = lastShift;
                        ActivateShift(_currentShift.Id);
                    }
                    else
                    {
                        using (var connection = new SqlConnection(_connectionString))
                        using (var command = new SqlCommand(@"
                DECLARE @ShiftNumber INT = 1;
                SELECT @ShiftNumber = ISNULL(MAX(ShiftNumber), 0) + 1 
                FROM Shifts 
                WHERE SellerId = @SellerId;
                
                INSERT INTO Shifts (SellerId, ShiftNumber, StartTime, Status, InitialCash)
                VALUES (@SellerId, @ShiftNumber, GETDATE(), 'Active', 0);
                
                SELECT SCOPE_IDENTITY() as ShiftId, @ShiftNumber as ShiftNumber;", connection))
                        {
                            command.Parameters.AddWithValue("@SellerId", _currentUser.Id);
                            connection.Open();

                            using (var reader = command.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    _currentShift = new ShiftInfo
                                    {
                                        Id = Convert.ToInt32(reader["ShiftId"]),
                                        ShiftNumber = Convert.ToInt32(reader["ShiftNumber"]),
                                        SellerId = _currentUser.Id,
                                        StartTime = DateTime.Now,
                                        Status = "Active",
                                        SellerName = _currentUser.FullName ?? "Фетляева Сабина Бекировна"
                                    };
                                }
                            }
                        }
                    }
                }

                LoadCurrentReceiptNumber();

                Dispatcher.Invoke(() =>
                {
                    ShiftNumberText.Text = $"Смена №{_currentShift.ShiftNumber}";
                    CurrentReceiptText.Text = $"Чек №{_receiptNumber}";
                    ReceiptNumberText.Text = $"Чек №{_receiptNumber}";
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка начала смены: {ex.Message}\nСмена будет начата локально.",
                    "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);

                _currentShift = new ShiftInfo
                {
                    Id = 1,
                    ShiftNumber = 1,
                    SellerId = _currentUser.Id,
                    StartTime = DateTime.Now,
                    Status = "Active",
                    SellerName = _currentUser.FullName ?? "Фетляева Сабина Бекировна"
                };

                Dispatcher.Invoke(() =>
                {
                    ShiftNumberText.Text = $"Смена №{_currentShift.ShiftNumber}";
                    CurrentReceiptText.Text = $"Чек №{_receiptNumber}";
                    ReceiptNumberText.Text = $"Чек №{_receiptNumber}";
                });
            }
        }

        private ShiftInfo GetLastShiftToday()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                using (var command = new SqlCommand(@"
        SELECT TOP 1 
            s.Id, s.ShiftNumber, s.SellerId, s.StartTime, s.EndTime, 
            s.InitialCash, s.TotalSales, s.TotalOrders, s.CashSales, s.CardSales, s.Status,
            u.FullName as SellerName
        FROM Shifts s
        LEFT JOIN Users u ON s.SellerId = u.Id
        WHERE s.SellerId = @SellerId 
          AND CONVERT(DATE, s.StartTime) = CONVERT(DATE, GETDATE())
          AND s.Status = 'Closed'
        ORDER BY s.StartTime DESC", connection))
                {
                    command.Parameters.AddWithValue("@SellerId", _currentUser.Id);
                    connection.Open();

                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new ShiftInfo
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                ShiftNumber = Convert.ToInt32(reader["ShiftNumber"]),
                                SellerId = Convert.ToInt32(reader["SellerId"]),
                                StartTime = Convert.ToDateTime(reader["StartTime"]),
                                EndTime = reader["EndTime"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["EndTime"]) : null,
                                InitialCash = Convert.ToDecimal(reader["InitialCash"]),
                                TotalSales = Convert.ToDecimal(reader["TotalSales"]),
                                TotalOrders = Convert.ToInt32(reader["TotalOrders"]),
                                Status = reader["Status"].ToString(),
                                SellerName = reader["SellerName"] != DBNull.Value ? reader["SellerName"].ToString() : "Неизвестно"
                            };
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка получения последней смены: {ex.Message}");
            }
            return null;
        }

        private void ActivateShift(int shiftId)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                using (var command = new SqlCommand(@"
        UPDATE Shifts 
        SET Status = 'Active',
            EndTime = NULL
        WHERE Id = @ShiftId", connection))
                {
                    command.Parameters.AddWithValue("@ShiftId", shiftId);
                    connection.Open();
                    command.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка активации смены: {ex.Message}");
            }
        }

        private ShiftInfo GetActiveShift()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                using (var command = new SqlCommand(@"
        SELECT TOP 1 
            s.Id, s.ShiftNumber, s.SellerId, s.StartTime, s.EndTime, 
            s.InitialCash, s.TotalSales, s.TotalOrders, s.CashSales, s.CardSales, s.Status,
            u.FullName as SellerName
        FROM Shifts s
        LEFT JOIN Users u ON s.SellerId = u.Id
        WHERE s.SellerId = @SellerId AND s.Status = 'Active'
        ORDER BY s.StartTime DESC", connection))
                {
                    command.Parameters.AddWithValue("@SellerId", _currentUser.Id);
                    connection.Open();

                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new ShiftInfo
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                ShiftNumber = Convert.ToInt32(reader["ShiftNumber"]),
                                SellerId = Convert.ToInt32(reader["SellerId"]),
                                StartTime = Convert.ToDateTime(reader["StartTime"]),
                                EndTime = reader["EndTime"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["EndTime"]) : null,
                                InitialCash = Convert.ToDecimal(reader["InitialCash"]),
                                TotalSales = Convert.ToDecimal(reader["TotalSales"]),
                                TotalOrders = Convert.ToInt32(reader["TotalOrders"]),
                                Status = reader["Status"].ToString(),
                                SellerName = reader["SellerName"] != DBNull.Value ? reader["SellerName"].ToString() : "Неизвестно"
                            };
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка получения активной смены: {ex.Message}");
            }
            return null;
        }

        private void CloseShiftBtn_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Вы уверены, что хотите закрыть смену?\nВсе чеки текущей смены будут сохранены.",
                                        "Закрытие смены",
                                        MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                CloseCurrentShift();
            }
        }

        private void CloseCurrentShift()
        {
            try
            {
                if (_currentShift != null)
                {
                    using (var connection = new SqlConnection(_connectionString))
                    using (var command = new SqlCommand(@"
            UPDATE Shifts 
            SET Status = 'Closed', 
                EndTime = GETDATE(),
                TotalSales = (SELECT ISNULL(SUM(TotalAmount), 0) FROM Orders WHERE ShiftId = @ShiftId),
                TotalOrders = (SELECT COUNT(*) FROM Orders WHERE ShiftId = @ShiftId)
            WHERE Id = @ShiftId", connection))
                    {
                        command.Parameters.AddWithValue("@ShiftId", _currentShift.Id);
                        connection.Open();
                        int rowsAffected = command.ExecuteNonQuery();

                        if (rowsAffected > 0)
                        {
                            MessageBox.Show($"Смена №{_currentShift.ShiftNumber} успешно закрыта!",
                                "Смена закрыта",
                                MessageBoxButton.OK, MessageBoxImage.Information);

                            _receiptNumber = 1;
                            this.Close();
                        }
                        else
                        {
                            MessageBox.Show("Не удалось закрыть смену", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
                else
                {
                    MessageBox.Show("Нет активной смены для закрытия.", "Внимание",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка закрытия смены: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void MinimizeBtn_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        private void CloseBtn_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Вы уверены, что хотите выйти?\nРекомендуется сначала закрыть смену.",
                                        "Выход",
                                        MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                this.Close();
            }
        }

        private void UpdateSellerInfo()
        {
            if (_currentUser != null)
            {
                Dispatcher.Invoke(() =>
                {
                    CashierName.Text = "Фетляева Сабина Бекировна";
                    CashierRole.Text = "Продавец-кассир";
                });
            }
        }

        private void MenuButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is string section)
            {
                ResetMenuButtons();
                button.Background = new SolidColorBrush(Color.FromArgb(255, 0, 122, 255));
                button.Foreground = Brushes.White;

                switch (section)
                {
                    case "products":
                        ShowProductsSection();
                        break;
                    case "receipts":
                        ShowReceiptsSection();
                        break;
                    case "shifts":
                        ShowShiftsSection();
                        break;
                }
            }
        }

        private void ResetMenuButtons()
        {
            var buttons = new[] { MenuProductsBtn, MenuReceiptsBtn, MenuShiftsBtn };
            var defaultColor = Color.FromArgb(255, 242, 242, 247);
            var textColor = Color.FromArgb(255, 0, 122, 255);

            foreach (var button in buttons)
            {
                button.Background = new SolidColorBrush(defaultColor);
                button.Foreground = new SolidColorBrush(textColor);
            }
        }

        private void ShowProductsSection()
        {
            SearchPanel.Visibility = Visibility.Visible;
            CategoriesPanelContainer.Visibility = Visibility.Visible;
            ReceiptsPanel.Visibility = Visibility.Collapsed;
            ShiftsPanel.Visibility = Visibility.Collapsed;

            ProductsContentPanel.Visibility = Visibility.Visible;
            ReceiptsContentPanel.Visibility = Visibility.Collapsed;
            ShiftsContentPanel.Visibility = Visibility.Collapsed;

            CategoryTitle.Text = "🛍️ Все товары";
        }

        private void ShowReceiptsSection()
        {
            SearchPanel.Visibility = Visibility.Collapsed;
            CategoriesPanelContainer.Visibility = Visibility.Collapsed;
            ReceiptsPanel.Visibility = Visibility.Visible;
            ShiftsPanel.Visibility = Visibility.Collapsed;

            ProductsContentPanel.Visibility = Visibility.Collapsed;
            ReceiptsContentPanel.Visibility = Visibility.Visible;
            ShiftsContentPanel.Visibility = Visibility.Collapsed;

            LoadReceipts();
        }

        private void ShowShiftsSection()
        {
            SearchPanel.Visibility = Visibility.Collapsed;
            CategoriesPanelContainer.Visibility = Visibility.Collapsed;
            ReceiptsPanel.Visibility = Visibility.Collapsed;
            ShiftsPanel.Visibility = Visibility.Visible;

            ProductsContentPanel.Visibility = Visibility.Collapsed;
            ReceiptsContentPanel.Visibility = Visibility.Collapsed;
            ShiftsContentPanel.Visibility = Visibility.Visible;

            LoadShiftsHistory();
        }

        private void LoadCategories()
        {
            try
            {
                _categories.Clear();
                if (CategoriesPanel == null) return;

                var mainCategories = new List<CategoryInfo>
            {
                new CategoryInfo { Id = 0, Name = "👕 Вся одежда", Icon = "👕", ProductCount = 0, Color = "#007AFF" },
                new CategoryInfo { Id = 1, Name = "👚 Женская одежда", Icon = "👚", ProductCount = 0, Color = "#FF3B30" },
                new CategoryInfo { Id = 2, Name = "👔 Мужская одежда", Icon = "👔", ProductCount = 0, Color = "#34C759" },
                new CategoryInfo { Id = 3, Name = "👶 Детская одежда", Icon = "👶", ProductCount = 0, Color = "#FF9500" },
                new CategoryInfo { Id = 4, Name = "🧥 Верхняя одежда", Icon = "🧥", ProductCount = 0, Color = "#AF52DE" },
                new CategoryInfo { Id = 5, Name = "👜 Аксессуары", Icon = "👜", ProductCount = 0, Color = "#5AC8FA" }
            };

                var allProducts = _productService.GetAllProducts();
                var availableProducts = allProducts.Where(p => p.Stock > 0).ToList();

                foreach (var category in mainCategories)
                {
                    category.ProductCount = GetProductCountByCategory(category.Id, availableProducts);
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

        private int GetProductCountByCategory(int categoryId, List<Product> products)
        {
            if (categoryId == 0) return products.Count;

            switch (categoryId)
            {
                case 1:
                    return products.Count(p =>
                        (!string.IsNullOrEmpty(p.Category) && p.Category.ToLower().Contains("жен")) ||
                        (!string.IsNullOrEmpty(p.Name) && p.Name.ToLower().Contains("жен")) ||
                        (!string.IsNullOrEmpty(p.Gender) && p.Gender.ToLower().Contains("жен")) ||
                        (!string.IsNullOrEmpty(p.Gender) && p.Gender.ToLower().Contains("female")));
                case 2:
                    return products.Count(p =>
                        (!string.IsNullOrEmpty(p.Category) && p.Category.ToLower().Contains("муж")) ||
                        (!string.IsNullOrEmpty(p.Name) && p.Name.ToLower().Contains("муж")) ||
                        (!string.IsNullOrEmpty(p.Gender) && p.Gender.ToLower().Contains("муж")) ||
                        (!string.IsNullOrEmpty(p.Gender) && p.Gender.ToLower().Contains("male")));
                case 3:
                    return products.Count(p =>
                        (!string.IsNullOrEmpty(p.Category) && p.Category.ToLower().Contains("дет")) ||
                        (!string.IsNullOrEmpty(p.Name) && p.Name.ToLower().Contains("дет")) ||
                        (!string.IsNullOrEmpty(p.Gender) && p.Gender.ToLower().Contains("дет")) ||
                        (!string.IsNullOrEmpty(p.Gender) && p.Gender.ToLower().Contains("kids")));
                case 4:
                    return products.Count(p =>
                        (!string.IsNullOrEmpty(p.Category) && (
                            p.Category.ToLower().Contains("верхн") ||
                            p.Category.ToLower().Contains("курт") ||
                            p.Category.ToLower().Contains("пальто") ||
                            p.Category.ToLower().Contains("пуховик"))) ||
                        (!string.IsNullOrEmpty(p.Name) && (
                            p.Name.ToLower().Contains("курт") ||
                            p.Name.ToLower().Contains("пальто") ||
                            p.Name.ToLower().Contains("пуховик") ||
                            p.Name.ToLower().Contains("шуба") ||
                            p.Name.ToLower().Contains("ветров") ||
                            p.Name.ToLower().Contains("плащ") ||
                            p.Name.ToLower().Contains("зимн"))));
                case 5:
                    return products.Count(p =>
                        (!string.IsNullOrEmpty(p.Category) && (
                            p.Category.ToLower().Contains("аксессуар") ||
                            p.Category.ToLower().Contains("сумк") ||
                            p.Category.ToLower().Contains("рем"))) ||
                        (!string.IsNullOrEmpty(p.Name) && (
                            p.Name.ToLower().Contains("аксессуар") ||
                            p.Name.ToLower().Contains("сумк") ||
                            p.Name.ToLower().Contains("рем") ||
                            p.Name.ToLower().Contains("перчат") ||
                            p.Name.ToLower().Contains("шарф") ||
                            p.Name.ToLower().Contains("шапк"))));
                default:
                    return 0;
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
                        (!string.IsNullOrEmpty(p.Category) && p.Category.ToLower().Contains("жен")) ||
                        (!string.IsNullOrEmpty(p.Name) && p.Name.ToLower().Contains("жен")) ||
                        (!string.IsNullOrEmpty(p.Gender) && p.Gender.ToLower().Contains("жен")) ||
                        (!string.IsNullOrEmpty(p.Gender) && p.Gender.ToLower().Contains("female"))).ToList();
                case 2:
                    return products.Where(p =>
                        (!string.IsNullOrEmpty(p.Category) && p.Category.ToLower().Contains("муж")) ||
                        (!string.IsNullOrEmpty(p.Name) && p.Name.ToLower().Contains("муж")) ||
                        (!string.IsNullOrEmpty(p.Gender) && p.Gender.ToLower().Contains("муж")) ||
                        (!string.IsNullOrEmpty(p.Gender) && p.Gender.ToLower().Contains("male"))).ToList();
                case 3:
                    return products.Where(p =>
                        (!string.IsNullOrEmpty(p.Category) && p.Category.ToLower().Contains("дет")) ||
                        (!string.IsNullOrEmpty(p.Name) && p.Name.ToLower().Contains("дет")) ||
                        (!string.IsNullOrEmpty(p.Gender) && p.Gender.ToLower().Contains("дет")) ||
                        (!string.IsNullOrEmpty(p.Gender) && p.Gender.ToLower().Contains("kids"))).ToList();
                case 4:
                    return products.Where(p =>
                        (!string.IsNullOrEmpty(p.Category) && (
                            p.Category.ToLower().Contains("верхн") ||
                            p.Category.ToLower().Contains("курт") ||
                            p.Category.ToLower().Contains("пальто") ||
                            p.Category.ToLower().Contains("пуховик"))) ||
                        (!string.IsNullOrEmpty(p.Name) && (
                            p.Name.ToLower().Contains("курт") ||
                            p.Name.ToLower().Contains("пальто") ||
                            p.Name.ToLower().Contains("пуховик") ||
                            p.Name.ToLower().Contains("шуба") ||
                            p.Name.ToLower().Contains("ветров") ||
                            p.Name.ToLower().Contains("плащ") ||
                            p.Name.ToLower().Contains("зимн")))).ToList();
                case 5:
                    return products.Where(p =>
                        (!string.IsNullOrEmpty(p.Category) && (
                            p.Category.ToLower().Contains("аксессуар") ||
                            p.Category.ToLower().Contains("сумк") ||
                            p.Category.ToLower().Contains("рем"))) ||
                        (!string.IsNullOrEmpty(p.Name) && (
                            p.Name.ToLower().Contains("аксессуар") ||
                            p.Name.ToLower().Contains("сумк") ||
                            p.Name.ToLower().Contains("рем") ||
                            p.Name.ToLower().Contains("перчат") ||
                            p.Name.ToLower().Contains("шарф") ||
                            p.Name.ToLower().Contains("шапк")))).ToList();
                default:
                    return products;
            }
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
                Width = 180,
                Height = 280,
                Margin = new Thickness(8),
                Cursor = Cursors.Hand,
                Tag = product
            };

            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(120) });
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
                FontSize = 40,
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
                MaxHeight = 30,
                Margin = new Thickness(0, 0, 0, 4)
            };

            var stockText = new TextBlock
            {
                Text = $"Остаток: {product.Stock} шт.",
                FontSize = 11,
                Foreground = product.Stock <= 5 ?
                    new SolidColorBrush(Color.FromArgb(255, 255, 59, 48)) :
                    new SolidColorBrush(Color.FromArgb(255, 142, 142, 147))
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

            var addButton = new Button
            {
                Content = "+",
                Style = (Style)FindResource("iOSAddToCartButton"),
                Width = 36,
                Height = 36,
                Padding = new Thickness(0),
                FontSize = 18,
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
            if (_currentUser == null)
            {
                MessageBox.Show("Ошибка авторизации!", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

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
                    Size = product.Size ?? "",
                    Color = product.Color ?? "",
                    Quantity = 1,
                    Price = product.Price,
                    Icon = GetProductIcon(product)
                };
                _cartItems.Add(cartItem);
            }

            UpdateCartSummary();
            ActivatePaymentButton();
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
                            UpdateCartSummary();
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
                        UpdateCartSummary();

                        if (_cartItems.Count == 0)
                        {
                            DeactivatePaymentButton();
                        }
                    }
                }
            }
        }

        private void UpdateCartSummary()
        {
            _totalAmount = _cartItems.Sum(item => item.TotalPrice);
            _itemsCount = _cartItems.Sum(item => item.Quantity);
        }

        private void ActivatePaymentButton()
        {
            Dispatcher.Invoke(() =>
            {
                TotalPaymentBtn.Style = (Style)FindResource("iOSTotalPaymentButtonActive");
                TotalPaymentBtn.IsEnabled = true;
                TotalPaymentBtn.Content = $"Итого к оплате {_totalAmount:N0} ₽";
                TotalPaymentBtn.ToolTip = $"Товаров в чеке: {_itemsCount}";
            });
        }

        private void DeactivatePaymentButton()
        {
            Dispatcher.Invoke(() =>
            {
                TotalPaymentBtn.Style = (Style)FindResource("iOSTotalPaymentButton");
                TotalPaymentBtn.IsEnabled = false;
                TotalPaymentBtn.Content = "Итого к оплате...";
                TotalPaymentBtn.ToolTip = "Добавьте товары в корзину";
            });
        }

        private void TotalPaymentBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_currentUser == null)
            {
                MessageBox.Show("Ошибка авторизации!", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ProcessPayment();
        }

        private void ProcessPayment()
        {
            if (_cartItems.Count == 0)
            {
                MessageBox.Show("Добавьте товары в чек", "Корзина пуста",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                SaveOrderToDatabase("Наличные");

                string receiptDetails = CreateReceiptDetails("Наличные");

                MessageBox.Show($"Оплата успешна!\n\nЧек №{_receiptNumber - 1}\nСумма: {_totalAmount:N0} ₽\nТоваров: {_itemsCount}",
                    "Оплата успешна",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                _cartItems.Clear();
                UpdateCartSummary();
                DeactivatePaymentButton();

                LoadProducts();

                if (ReceiptsContentPanel.Visibility == Visibility.Visible)
                {
                    LoadReceipts();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении заказа: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveOrderToDatabase(string paymentMethod)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();

                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        string orderNumber = GetNextOrderNumber(connection, transaction);

                        var orderCommand = new SqlCommand(@"
                INSERT INTO Orders (OrderNumber, SellerId, ShiftId, OrderDate, Status, 
                                  TotalAmount, PaymentMethod, PaymentStatus, CustomerName)
                OUTPUT INSERTED.Id
                VALUES (@OrderNumber, @SellerId, @ShiftId, @OrderDate, @Status, 
                       @TotalAmount, @PaymentMethod, @PaymentStatus, 'Покупатель')",
                            connection, transaction);

                        orderCommand.Parameters.AddWithValue("@OrderNumber", orderNumber);
                        orderCommand.Parameters.AddWithValue("@SellerId", _currentUser?.Id ?? 2);
                        orderCommand.Parameters.AddWithValue("@ShiftId", _currentShift?.Id ?? 1);
                        orderCommand.Parameters.AddWithValue("@OrderDate", DateTime.Now);
                        orderCommand.Parameters.AddWithValue("@Status", "Delivered");
                        orderCommand.Parameters.AddWithValue("@TotalAmount", _totalAmount);
                        orderCommand.Parameters.AddWithValue("@PaymentMethod", paymentMethod);
                        orderCommand.Parameters.AddWithValue("@PaymentStatus", "Paid");

                        int orderId = (int)orderCommand.ExecuteScalar();

                        foreach (var item in _cartItems)
                        {
                            var detailCommand = new SqlCommand(@"
                    INSERT INTO OrderDetails (OrderId, ProductId, Quantity, UnitPrice, TotalPrice, Size, Color)
                    VALUES (@OrderId, @ProductId, @Quantity, @UnitPrice, @TotalPrice, @Size, @Color)",
                                connection, transaction);

                            detailCommand.Parameters.AddWithValue("@OrderId", orderId);
                            detailCommand.Parameters.AddWithValue("@ProductId", item.ProductId);
                            detailCommand.Parameters.AddWithValue("@Quantity", item.Quantity);
                            detailCommand.Parameters.AddWithValue("@UnitPrice", item.Price);
                            detailCommand.Parameters.AddWithValue("@TotalPrice", item.TotalPrice);
                            detailCommand.Parameters.AddWithValue("@Size", (object)item.Size ?? DBNull.Value);
                            detailCommand.Parameters.AddWithValue("@Color", (object)item.Color ?? DBNull.Value);

                            detailCommand.ExecuteNonQuery();

                            var updateStockCommand = new SqlCommand(@"
                    UPDATE Products 
                    SET Stock = Stock - @Quantity 
                    WHERE Id = @ProductId AND Stock >= @Quantity",
                                connection, transaction);

                            updateStockCommand.Parameters.AddWithValue("@ProductId", item.ProductId);
                            updateStockCommand.Parameters.AddWithValue("@Quantity", item.Quantity);

                            int rowsAffected = updateStockCommand.ExecuteNonQuery();
                            if (rowsAffected == 0)
                            {
                                throw new Exception($"Недостаточно товара на складе для продукта ID: {item.ProductId}");
                            }
                        }

                        var updateShiftCommand = new SqlCommand(@"
                UPDATE Shifts 
                SET TotalSales = TotalSales + @TotalAmount,
                    TotalOrders = TotalOrders + 1
                WHERE Id = @ShiftId",
                            connection, transaction);

                        updateShiftCommand.Parameters.AddWithValue("@ShiftId", _currentShift?.Id ?? 1);
                        updateShiftCommand.Parameters.AddWithValue("@TotalAmount", _totalAmount);
                        updateShiftCommand.Parameters.AddWithValue("@PaymentMethod", paymentMethod);
                        updateShiftCommand.ExecuteNonQuery();

                        transaction.Commit();

                        _receiptNumber++;
                        ReceiptNumberText.Text = $"Чек №{_receiptNumber}";
                        CurrentReceiptText.Text = $"Чек №{_receiptNumber}";
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw new Exception($"Ошибка при сохранении заказа: {ex.Message}");
                    }
                }
            }
        }

        private string GetNextOrderNumber(SqlConnection connection, SqlTransaction transaction)
        {
            try
            {
                string datePart = DateTime.Now.ToString("yyyyMMdd");
                int shiftNumber = _currentShift?.ShiftNumber ?? 1;

                string query = @"
        SELECT ISNULL(MAX(
            CAST(RIGHT(OrderNumber, 3) AS INT)
        ), 0) + 1
        FROM Orders 
        WHERE OrderNumber LIKE @Pattern 
        AND ShiftId = @ShiftId";

                using (var command = new SqlCommand(query, connection, transaction))
                {
                    string pattern = $"ORD-S{shiftNumber:00}-{datePart}-%";
                    command.Parameters.AddWithValue("@Pattern", pattern);
                    command.Parameters.AddWithValue("@ShiftId", _currentShift?.Id ?? 1);

                    object result = command.ExecuteScalar();
                    int nextNumber = result != DBNull.Value ? Convert.ToInt32(result) : 1;

                    if (nextNumber > 999)
                    {
                        nextNumber = 1;
                    }

                    return $"ORD-S{shiftNumber:00}-{datePart}-{nextNumber:000}";
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка генерации номера заказа: {ex.Message}");
                int shiftNumber = _currentShift?.ShiftNumber ?? 1;
                return $"ORD-S{shiftNumber:00}-{DateTime.Now:yyyyMMddHHmmss}-{_receiptNumber:000}";
            }
        }

        private string CreateReceiptDetails(string paymentMethod)
        {
            string receiptDetails = $"=== ЧЕК №{_receiptNumber} ===\n" +
                                   $"Магазин: Ф-Студия\n" +
                                   $"Дата: {DateTime.Now:dd.MM.yyyy HH:mm}\n" +
                                   $"Смена: №{_currentShift?.ShiftNumber ?? 1}\n" +
                                   $"Продавец: Фетляева Сабина Бекировна\n" +
                                   $"Оплата: {paymentMethod}\n" +
                                   "===========================\n\n";

            foreach (var item in _cartItems)
            {
                receiptDetails += $"{item.Name}\n" +
                                 $"{item.Details}\n" +
                                 $"{item.Quantity} × {item.Price:N0} ₽ = {item.TotalPrice:N0} ₽\n\n";
            }

            receiptDetails += "===========================\n" +
                             $"ИТОГО: {_totalAmount:N0} ₽\n" +
                             $"Товаров: {_itemsCount}\n" +
                             "===========================\n" +
                             "СПАСИБО ЗА ПОКУПКУ!\n" +
                             "Ф-СТУДИЯ\n";

            return receiptDetails;
        }

        private string GetProductIcon(Product product)
        {
            string name = product.Name?.ToLower() ?? "";
            string category = product.Category?.ToLower() ?? "";

            if (name.Contains("рубаш") || category.Contains("рубаш")) return "👔";
            if (name.Contains("брюк") || name.Contains("джинс") || category.Contains("брюк")) return "👖";
            if (name.Contains("плать") || category.Contains("плать")) return "👗";
            if (name.Contains("юбк") || category.Contains("юбк")) return "👗";
            if (name.Contains("блуз") || category.Contains("блуз")) return "👚";
            if (name.Contains("футбол") || category.Contains("футбол")) return "👕";
            if (name.Contains("пиджак") || category.Contains("пиджак")) return "🤵";
            if (name.Contains("куртк") || name.Contains("пальто") || name.Contains("пуховик") ||
                category.Contains("курт") || category.Contains("пальто")) return "🧥";
            if (name.Contains("свитер") || category.Contains("свитер")) return "🧶";
            if (name.Contains("шорт") || category.Contains("шорт")) return "🩳";
            if (name.Contains("сумк") || category.Contains("сумк")) return "👜";
            if (name.Contains("рем") || category.Contains("рем")) return "🧳";
            if (name.Contains("перчат")) return "🧤";
            if (name.Contains("шарф")) return "🧣";
            if (name.Contains("шапк")) return "🧢";
            if (name.Contains("обув") || category.Contains("обув")) return "👟";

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

        private void LoadCurrentReceiptNumber()
        {
            try
            {
                if (_currentShift == null)
                {
                    _receiptNumber = 1;
                    return;
                }

                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string query = @"
            SELECT ISNULL(MAX(
                CAST(RIGHT(OrderNumber, 3) AS INT)
            ), 0)
            FROM Orders 
            WHERE ShiftId = @ShiftId";

                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@ShiftId", _currentShift.Id);
                        var result = command.ExecuteScalar();

                        if (result != DBNull.Value)
                        {
                            int lastReceiptNumber = Convert.ToInt32(result);
                            _receiptNumber = lastReceiptNumber + 1;

                            Console.WriteLine($"DEBUG: Смена ID: {_currentShift.Id}, Номер: {_currentShift.ShiftNumber}, " +
                                            $"Последний чек: {lastReceiptNumber}, Следующий: {_receiptNumber}");
                        }
                        else
                        {
                            _receiptNumber = 1;
                            Console.WriteLine($"DEBUG: Смена ID: {_currentShift.Id}, Номер: {_currentShift.ShiftNumber}, " +
                                            $"Первый чек: {_receiptNumber}");
                        }
                    }
                }

                ReceiptNumberText.Text = $"Чек №{_receiptNumber}";
                CurrentReceiptText.Text = $"Чек №{_receiptNumber}";
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка загрузки номера чека: {ex.Message}");
                _receiptNumber = 1;
                ReceiptNumberText.Text = $"Чек №{_receiptNumber}";
                CurrentReceiptText.Text = $"Чек №{_receiptNumber}";
            }
        }

        private void FilterDate_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is string filter)
            {
                _currentDateFilter = filter;
                ResetDateFilterButtons();

                var color = Color.FromArgb(255, 0, 122, 255);
                button.Background = new SolidColorBrush(color);
                button.Foreground = Brushes.White;

                switch (filter)
                {
                    case "today":
                        ReceiptsFilterText.Text = "Чеки за сегодня";
                        break;
                    case "week":
                        ReceiptsFilterText.Text = "Чеки за неделю";
                        break;
                    case "month":
                        ReceiptsFilterText.Text = "Чеки за месяц";
                        break;
                }

                LoadReceipts();
            }
        }

        private void ResetDateFilterButtons()
        {
            var buttons = new[] { FilterTodayBtn, FilterWeekBtn, FilterMonthBtn };
            var defaultColor = Color.FromArgb(255, 242, 242, 247);
            var textColor = Color.FromArgb(255, 0, 122, 255);

            foreach (var button in buttons)
            {
                if (button != null)
                {
                    button.Background = new SolidColorBrush(defaultColor);
                    button.Foreground = new SolidColorBrush(textColor);
                }
            }
        }

        private void LoadReceipts()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string dateFilter = "";
                    switch (_currentDateFilter)
                    {
                        case "today":
                            dateFilter = "AND CONVERT(DATE, o.OrderDate) = CONVERT(DATE, GETDATE())";
                            break;
                        case "week":
                            dateFilter = "AND o.OrderDate >= DATEADD(DAY, -7, GETDATE())";
                            break;
                        case "month":
                            dateFilter = "AND o.OrderDate >= DATEADD(MONTH, -1, GETDATE())";
                            break;
                    }

                    string query = $@"
                    SELECT 
                        o.Id,
                        o.OrderNumber,
                        o.OrderDate,
                        o.TotalAmount,
                        o.PaymentMethod,
                        o.Status,
                        u.FullName as SellerName,
                        (SELECT COUNT(*) FROM OrderDetails WHERE OrderId = o.Id) as ItemsCount,
                        s.ShiftNumber
                    FROM Orders o
                    LEFT JOIN Users u ON o.SellerId = u.Id
                    LEFT JOIN Shifts s ON o.ShiftId = s.Id
                    WHERE 1=1 {dateFilter}
                    ORDER BY o.OrderDate DESC";

                    using (var command = new SqlCommand(query, connection))
                    {
                        using (var reader = command.ExecuteReader())
                        {
                            _allReceipts.Clear();
                            while (reader.Read())
                            {
                                var receipt = new ReceiptInfo
                                {
                                    Id = reader.GetInt32(0),
                                    OrderNumber = reader.GetString(1),
                                    OrderDate = reader.GetDateTime(2),
                                    TotalAmount = reader.GetDecimal(3),
                                    PaymentMethod = reader.GetString(4),
                                    Status = reader.GetString(5),
                                    SellerName = reader.IsDBNull(6) ? "Неизвестно" : reader.GetString(6),
                                    ItemsCount = reader.GetInt32(7),
                                    ShiftNumber = reader["ShiftNumber"] != DBNull.Value ? reader.GetInt32(8) : 0
                                };
                                _allReceipts.Add(receipt);
                            }
                        }
                    }

                    foreach (var receipt in _allReceipts)
                    {
                        string detailsQuery = @"
                        SELECT 
                            p.Name,
                            od.Quantity,
                            od.UnitPrice
                        FROM OrderDetails od
                        INNER JOIN Products p ON od.ProductId = p.Id
                        WHERE od.OrderId = @OrderId";

                        using (var detailsCommand = new SqlCommand(detailsQuery, connection))
                        {
                            detailsCommand.Parameters.AddWithValue("@OrderId", receipt.Id);
                            using (var detailsReader = detailsCommand.ExecuteReader())
                            {
                                while (detailsReader.Read())
                                {
                                    receipt.Items.Add(new ReceiptItemInfo
                                    {
                                        ProductName = detailsReader.GetString(0),
                                        Quantity = detailsReader.GetInt32(1),
                                        Price = detailsReader.GetDecimal(2)
                                    });
                                }
                            }
                        }
                    }

                    DisplayReceipts();
                    UpdateReceiptsStatistics();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки чеков: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateReceiptsStatistics()
        {
            Dispatcher.Invoke(() =>
            {
                TotalReceiptsText.Text = _allReceipts.Count.ToString();
                TotalReceiptsAmountText.Text = $"{_allReceipts.Sum(r => r.TotalAmount):N0} ₽";
            });
        }

        private void DisplayReceipts()
        {
            var receiptsPanel = ReceiptsListPanel as StackPanel;
            if (receiptsPanel == null) return;

            receiptsPanel.Children.Clear();

            if (!_allReceipts.Any())
            {
                var noReceiptsText = new TextBlock
                {
                    Text = "Нет чеков за выбранный период",
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 20, 0, 0),
                    Foreground = new SolidColorBrush(Color.FromArgb(255, 142, 142, 147))
                };
                receiptsPanel.Children.Add(noReceiptsText);
                return;
            }

            foreach (var receipt in _allReceipts)
            {
                var receiptCard = CreateReceiptCard(receipt);
                receiptsPanel.Children.Add(receiptCard);
            }
        }

        private Border CreateReceiptCard(ReceiptInfo receipt)
        {
            var card = new Border
            {
                Style = (Style)FindResource("iOSProductCard"),
                Margin = new Thickness(0, 0, 0, 10),
                Cursor = Cursors.Hand
            };

            card.MouseDown += (s, e) => ShowReceiptDetails(receipt);

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var mainStackPanel = new StackPanel();
            Grid.SetColumn(mainStackPanel, 0);

            var headerStackPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 0, 0, 8)
            };

            var orderNumberText = new TextBlock
            {
                Text = $"📋 Чек {receipt.OrderNumber}",
                FontWeight = FontWeights.SemiBold,
                FontSize = 14
            };

            var shiftText = new TextBlock
            {
                Text = $" • Смена №{receipt.ShiftNumber}",
                FontSize = 14,
                Foreground = new SolidColorBrush(Color.FromArgb(255, 142, 142, 147))
            };

            var dateText = new TextBlock
            {
                Text = $" • {receipt.OrderDate:dd.MM.yyyy HH:mm}",
                FontSize = 14,
                Foreground = new SolidColorBrush(Color.FromArgb(255, 142, 142, 147))
            };

            headerStackPanel.Children.Add(orderNumberText);
            headerStackPanel.Children.Add(shiftText);
            headerStackPanel.Children.Add(dateText);

            var sellerText = new TextBlock
            {
                Text = $"👤 {receipt.SellerName}",
                FontSize = 13,
                Margin = new Thickness(0, 0, 0, 4),
                Foreground = new SolidColorBrush(Color.FromArgb(255, 142, 142, 147))
            };

            var itemsText = new TextBlock
            {
                Text = $"🛍️ {receipt.ItemsCount} товаров",
                FontSize = 13,
                Margin = new Thickness(0, 0, 0, 4),
                Foreground = new SolidColorBrush(Color.FromArgb(255, 142, 142, 147))
            };

            mainStackPanel.Children.Add(headerStackPanel);
            mainStackPanel.Children.Add(sellerText);
            mainStackPanel.Children.Add(itemsText);

            var amountPanel = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(amountPanel, 1);

            var amountText = new TextBlock
            {
                Text = $"{receipt.TotalAmount:N0} ₽",
                FontWeight = FontWeights.Bold,
                FontSize = 16,
                Foreground = new SolidColorBrush(Color.FromArgb(255, 0, 122, 255))
            };

            var methodText = new TextBlock
            {
                Text = receipt.PaymentMethod,
                FontSize = 12,
                HorizontalAlignment = HorizontalAlignment.Right,
                Foreground = new SolidColorBrush(Color.FromArgb(255, 142, 142, 147))
            };

            amountPanel.Children.Add(amountText);
            amountPanel.Children.Add(methodText);

            grid.Children.Add(mainStackPanel);
            grid.Children.Add(amountPanel);

            card.Child = grid;
            return card;
        }

        private void ShowReceiptDetails(ReceiptInfo receipt)
        {
            var detailsWindow = new Window
            {
                Title = $"Чек {receipt.OrderNumber}",
                Width = 500,
                Height = 600,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Background = new SolidColorBrush(Color.FromArgb(255, 242, 242, 247))
            };

            var scrollViewer = new ScrollViewer();
            var stackPanel = new StackPanel { Margin = new Thickness(20) };

            var headerText = new TextBlock
            {
                Text = $"📋 Чек {receipt.OrderNumber}",
                FontSize = 20,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 20)
            };

            var infoSection = CreateInfoSection("📊 Информация о чеке", new Dictionary<string, string>
        {
            { "Номер чека", receipt.OrderNumber },
            { "Дата и время", receipt.OrderDate.ToString("dd.MM.yyyy HH:mm:ss") },
            { "Смена", $"№{receipt.ShiftNumber}" },
            { "Продавец", receipt.SellerName },
            { "Способ оплаты", receipt.PaymentMethod },
            { "Статус", receipt.Status },
            { "Товаров", receipt.ItemsCount.ToString() },
            { "Общая сумма", $"{receipt.TotalAmount:N0} ₽" }
        });

            var itemsBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(255, 255, 255, 255)),
                CornerRadius = new CornerRadius(10),
                Margin = new Thickness(0, 15, 0, 0),
                Padding = new Thickness(15)
            };

            var itemsStackPanel = new StackPanel();

            var itemsTitle = new TextBlock
            {
                Text = "🛒 Товары в чеке",
                FontWeight = FontWeights.Bold,
                FontSize = 16,
                Margin = new Thickness(0, 0, 0, 10)
            };
            itemsStackPanel.Children.Add(itemsTitle);

            foreach (var item in receipt.Items)
            {
                var itemGrid = new Grid();
                itemGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(3, GridUnitType.Star) });
                itemGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                itemGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
                itemGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });

                var nameText = new TextBlock
                {
                    Text = item.ProductName,
                    TextWrapping = TextWrapping.Wrap
                };
                Grid.SetColumn(nameText, 0);

                var quantityText = new TextBlock
                {
                    Text = $"×{item.Quantity}",
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                Grid.SetColumn(quantityText, 1);

                var priceText = new TextBlock
                {
                    Text = $"{item.Price:N0} ₽",
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(5, 0, 0, 0)
                };
                Grid.SetColumn(priceText, 2);

                var totalText = new TextBlock
                {
                    Text = $"{item.TotalPrice:N0} ₽",
                    HorizontalAlignment = HorizontalAlignment.Right,
                    FontWeight = FontWeights.SemiBold
                };
                Grid.SetColumn(totalText, 3);

                itemGrid.Children.Add(nameText);
                itemGrid.Children.Add(quantityText);
                itemGrid.Children.Add(priceText);
                itemGrid.Children.Add(totalText);

                itemsStackPanel.Children.Add(itemGrid);
            }

            itemsBorder.Child = itemsStackPanel;

            stackPanel.Children.Add(headerText);
            stackPanel.Children.Add(infoSection);
            stackPanel.Children.Add(itemsBorder);

            scrollViewer.Content = stackPanel;
            detailsWindow.Content = scrollViewer;
            detailsWindow.ShowDialog();
        }

        private Border CreateInfoSection(string title, Dictionary<string, string> items)
        {
            var sectionBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(255, 255, 255, 255)),
                CornerRadius = new CornerRadius(10),
                Margin = new Thickness(0, 15, 0, 0),
                Padding = new Thickness(15)
            };

            var stackPanel = new StackPanel();

            var titleText = new TextBlock
            {
                Text = title,
                FontWeight = FontWeights.Bold,
                FontSize = 16,
                Margin = new Thickness(0, 0, 0, 10)
            };

            stackPanel.Children.Add(titleText);

            foreach (var item in items)
            {
                var itemGrid = new Grid();
                itemGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                itemGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });

                var keyText = new TextBlock
                {
                    Text = item.Key + ":",
                    FontWeight = FontWeights.Medium,
                    Foreground = new SolidColorBrush(Color.FromArgb(255, 142, 142, 147))
                };
                Grid.SetColumn(keyText, 0);

                var valueText = new TextBlock
                {
                    Text = item.Value ?? "Не указано",
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(10, 0, 0, 0)
                };
                Grid.SetColumn(valueText, 1);

                itemGrid.Children.Add(keyText);
                itemGrid.Children.Add(valueText);
                stackPanel.Children.Add(itemGrid);
            }

            sectionBorder.Child = stackPanel;
            return sectionBorder;
        }

        private void LoadShiftsHistory()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string query = @"
                    SELECT 
                        s.Id,
                        s.ShiftNumber,
                        s.StartTime,
                        s.EndTime,
                        s.TotalSales,
                        s.TotalOrders,
                        s.Status,
                        u.FullName as SellerName
                    FROM Shifts s
                    LEFT JOIN Users u ON s.SellerId = u.Id
                    WHERE s.SellerId = @SellerId
                    ORDER BY s.StartTime DESC";

                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@SellerId", _currentUser.Id);

                        using (var reader = command.ExecuteReader())
                        {
                            DisplayShifts(reader);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки истории смен: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DisplayShifts(SqlDataReader reader)
        {
            var shiftsPanel = ShiftsListPanelContent as StackPanel;
            if (shiftsPanel == null) return;

            shiftsPanel.Children.Clear();

            bool hasShifts = false;
            while (reader.Read())
            {
                hasShifts = true;

                // Используем правильные индексы
                var shiftCard = CreateShiftCard(
                    shiftNumber: reader.GetInt32(1),
                    startTime: reader.GetDateTime(2),
                    endTime: reader.IsDBNull(3) ? (DateTime?)null : reader.GetDateTime(3), // Проверяем на DBNull
                    totalSales: reader.GetDecimal(4),
                    totalOrders: reader.GetInt32(5),
                    status: reader.GetString(6), // Индекс для статуса, возможно, нужно изменить
                    sellerName: reader.IsDBNull(7) ? "Неизвестно" : reader.GetString(7) // Индекс для имени продавца
                );

                shiftsPanel.Children.Add(shiftCard);
            }

            if (!hasShifts)
            {
                var noShiftsText = new TextBlock
                {
                    Text = "Нет данных о сменах",
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 20, 0, 0),
                    Foreground = new SolidColorBrush(Color.FromArgb(255, 142, 142, 147))
                };
                shiftsPanel.Children.Add(noShiftsText);
            }
        }

        private Border CreateShiftCard(int shiftNumber, DateTime startTime, DateTime? endTime,
                                      decimal totalSales, int totalOrders, string status, string sellerName)
        {
            var card = new Border
            {
                Style = (Style)FindResource("iOSProductCard"),
                Margin = new Thickness(0, 0, 0, 10)
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var mainStackPanel = new StackPanel();
            Grid.SetColumn(mainStackPanel, 0);

            var headerStackPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 0, 0, 8)
            };

            var shiftNumberText = new TextBlock
            {
                Text = $"📊 Смена №{shiftNumber}",
                FontWeight = FontWeights.SemiBold,
                FontSize = 14
            };

            var statusText = new TextBlock
            {
                Text = $" • {status}",
                FontSize = 14,
                Foreground = status == "Active" ?
                    new SolidColorBrush(Color.FromArgb(255, 76, 217, 100)) :
                    new SolidColorBrush(Color.FromArgb(255, 142, 142, 147))
            };

            headerStackPanel.Children.Add(shiftNumberText);
            headerStackPanel.Children.Add(statusText);

            var timeText = new TextBlock
            {
                Text = $"🕒 {startTime:dd.MM.yyyy HH:mm}" + (endTime.HasValue ? $" - {endTime:HH:mm}" : ""),
                FontSize = 13,
                Margin = new Thickness(0, 0, 0, 4),
                Foreground = new SolidColorBrush(Color.FromArgb(255, 142, 142, 147))
            };

            var ordersText = new TextBlock
            {
                Text = $"🛍️ {totalOrders} чеков",
                FontSize = 13,
                Margin = new Thickness(0, 0, 0, 4),
                Foreground = new SolidColorBrush(Color.FromArgb(255, 142, 142, 147))
            };

            var sellerText = new TextBlock
            {
                Text = $"👤 {sellerName}",
                FontSize = 13,
                Margin = new Thickness(0, 0, 0, 4),
                Foreground = new SolidColorBrush(Color.FromArgb(255, 142, 142, 147))
            };

            mainStackPanel.Children.Add(headerStackPanel);
            mainStackPanel.Children.Add(timeText);
            mainStackPanel.Children.Add(ordersText);
            mainStackPanel.Children.Add(sellerText);

            var amountPanel = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(amountPanel, 1);

            var amountText = new TextBlock
            {
                Text = $"{totalSales:N0} ₽",
                FontWeight = FontWeights.Bold,
                FontSize = 16,
                Foreground = new SolidColorBrush(Color.FromArgb(255, 0, 122, 255))
            };


            amountPanel.Children.Add(amountText);

            grid.Children.Add(mainStackPanel);
            grid.Children.Add(amountPanel);

            card.Child = grid;
            return card;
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
            string searchText = SearchBox.Text.Trim().ToLower();

            if (searchText == "артикул или название...")
            {
                DisplayProducts();
                return;
            }

            if (ProductsPanel == null || !(ProductsPanel is WrapPanel productsWrapPanel)) return;

            productsWrapPanel.Children.Clear();

            var filteredProducts = _products.Where(p =>
                (!string.IsNullOrEmpty(p.Name) && p.Name.ToLower().Contains(searchText)) ||
                (!string.IsNullOrEmpty(p.SKU) && p.SKU.ToLower().Contains(searchText)) ||
                (!string.IsNullOrEmpty(p.Brand) && p.Brand.ToLower().Contains(searchText)) ||
                (!string.IsNullOrEmpty(p.Color) && p.Color.ToLower().Contains(searchText))).ToList();

            foreach (var product in filteredProducts)
            {
                var card = CreateProductCard(product);
                productsWrapPanel.Children.Add(card);
            }
        }

        private void Window_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            var windowContextMenu = new ContextMenu();

            var refreshItem = new MenuItem { Header = "🔄 Обновить данные" };
            refreshItem.Click += (s, e2) => LoadProducts();

            var clearCartItem = new MenuItem { Header = "🛒 Очистить корзину" };
            clearCartItem.Click += (s, e2) =>
            {
                _cartItems.Clear();
                UpdateCartSummary();
                DeactivatePaymentButton();
            };

            windowContextMenu.Items.Add(refreshItem);
            windowContextMenu.Items.Add(new Separator());
            windowContextMenu.Items.Add(clearCartItem);

            windowContextMenu.Placement = PlacementMode.MousePoint;
            windowContextMenu.IsOpen = true;
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            this.DragMove();
        }
    }
}
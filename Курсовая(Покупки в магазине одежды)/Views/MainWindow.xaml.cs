using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Курсовая_Покупки_в_магазине_одежды_.Models;
using Курсовая_Покупки_в_магазине_одежды_.Services;

namespace Курсовая_Покупки_в_магазине_одежды_.Views
{
    // Простые конвертеры совместимые с C# 7.3
    public class RoleToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value is string role)
            {
                if (role == "Admin")
                    return new SolidColorBrush(Color.FromArgb(255, 220, 53, 69)); // Красный
                else if (role == "Seller")
                    return new SolidColorBrush(Color.FromArgb(255, 40, 167, 69)); // Зеленый
                else if (role == "Client")
                    return new SolidColorBrush(Color.FromArgb(255, 108, 117, 125)); // Серый
                else
                    return new SolidColorBrush(Color.FromArgb(255, 108, 117, 125));
            }
            return new SolidColorBrush(Color.FromArgb(255, 108, 117, 125));
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class BoolToStatusConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value is bool isActive)
            {
                if (isActive)
                    return new SolidColorBrush(Color.FromArgb(255, 40, 167, 69));
                else
                    return new SolidColorBrush(Color.FromArgb(255, 220, 53, 69));
            }
            return new SolidColorBrush(Color.FromArgb(255, 220, 53, 69));
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class BoolToStatusTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value is bool isActive)
            {
                if (isActive)
                    return "Активен";
                else
                    return "Заблокирован";
            }
            return "Неизвестно";
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    // Классы для отчетов
    public class SalesByCategory
    {
        public string CategoryName { get; set; }
        public decimal TotalSales { get; set; }
        public int QuantitySold { get; set; }
        public double Percentage { get; set; }
    }

    public class SalesDetail
    {
        public string ProductName { get; set; }
        public string Category { get; set; }
        public int QuantitySold { get; set; }
        public decimal Revenue { get; set; }
        public DateTime SaleDate { get; set; }
    }

    public class TopProduct
    {
        public string Name { get; set; }
        public int QuantitySold { get; set; }
        public decimal Revenue { get; set; }
        public string Category { get; set; }
    }

    public partial class MainWindow : Window
    {
        private readonly string _connectionString = "Data Source=.\\SQLEXPRESS;Initial Catalog=ClothingStoreDB;Integrated Security=True;TrustServerCertificate=True;";

        private UserService _userService;
        private ProductService _productService;
        private ObservableCollection<User> _users;
        private ObservableCollection<Product> _products;
        private ObservableCollection<OrderInfo> _orders;
        private ObservableCollection<CategoryInfo> _categories;
        private ObservableCollection<SalesDetail> _salesDetails;
        private ObservableCollection<SalesByCategory> _salesByCategory;
        private ObservableCollection<TopProduct> _topProducts;

        private User _currentUser;

        // Цвета для диаграммы
        private readonly Color[] _chartColors = new Color[]
        {
            Color.FromArgb(255, 128, 0, 32),   // Бургунди
            Color.FromArgb(255, 52, 199, 89),   // iOS Green
            Color.FromArgb(255, 0, 122, 255),   // iOS Blue
            Color.FromArgb(255, 255, 149, 0),   // iOS Orange
            Color.FromArgb(255, 175, 82, 222),  // iOS Purple
            Color.FromArgb(255, 255, 45, 85),   // iOS Pink
            Color.FromArgb(255, 90, 200, 250),  // iOS Light Blue
            Color.FromArgb(255, 255, 204, 0),   // iOS Yellow
            Color.FromArgb(255, 88, 86, 214),   // iOS Indigo
            Color.FromArgb(255, 255, 59, 48)    // iOS Red
        };

        public class OrderInfo
        {
            public int Id { get; set; }
            public string OrderNumber { get; set; }
            public DateTime OrderDate { get; set; }
            public string CustomerName { get; set; }
            public decimal TotalAmount { get; set; }
            public string PaymentMethod { get; set; }
            public string Status { get; set; }
            public string SellerName { get; set; }
            public int UserId { get; set; }
        }

        public class CategoryInfo
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public string Description { get; set; }
            public int ProductCount { get; set; }
        }

        // Класс для истории изменений ролей
        public class RoleChangeHistory
        {
            public int Id { get; set; }
            public int UserId { get; set; }
            public string OldRole { get; set; }
            public string NewRole { get; set; }
            public int ChangedByUserId { get; set; }
            public string ChangedByName { get; set; }
            public DateTime ChangeDate { get; set; }
            public string Reason { get; set; }
        }

        public MainWindow()
        {
            try
            {
                InitializeComponent();

                // Инициализируем сервисы
                _userService = new UserService();
                _productService = new ProductService();

                // Инициализируем коллекции
                _users = new ObservableCollection<User>();
                _products = new ObservableCollection<Product>();
                _orders = new ObservableCollection<OrderInfo>();
                _categories = new ObservableCollection<CategoryInfo>();
                _salesDetails = new ObservableCollection<SalesDetail>();
                _salesByCategory = new ObservableCollection<SalesByCategory>();
                _topProducts = new ObservableCollection<TopProduct>();

                // Создаем пользователя по умолчанию для тестирования
                _currentUser = new User()
                {
                    Id = 1,
                    Username = "admin",
                    FullName = "Администратор системы",
                    Role = "Admin",
                    IsActive = true,
                    Email = "admin@store.local"
                };
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка инициализации окна: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Конструктор с параметрами
        public MainWindow(User currentUser) : this()
        {
            if (currentUser != null)
            {
                _currentUser = currentUser;
            }
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                this.Left = (SystemParameters.PrimaryScreenWidth - this.Width) / 2;
                this.Top = (SystemParameters.PrimaryScreenHeight - this.Height) / 2;

                // Проверяем и инициализируем если нужно
                if (_userService == null)
                    _userService = new UserService();
                if (_productService == null)
                    _productService = new ProductService();
                if (_users == null)
                    _users = new ObservableCollection<User>();
                if (_products == null)
                    _products = new ObservableCollection<Product>();
                if (_orders == null)
                    _orders = new ObservableCollection<OrderInfo>();
                if (_categories == null)
                    _categories = new ObservableCollection<CategoryInfo>();
                if (_salesDetails == null)
                    _salesDetails = new ObservableCollection<SalesDetail>();
                if (_salesByCategory == null)
                    _salesByCategory = new ObservableCollection<SalesByCategory>();
                if (_topProducts == null)
                    _topProducts = new ObservableCollection<TopProduct>();
                if (_currentUser == null)
                {
                    _currentUser = new User()
                    {
                        Id = 1,
                        Username = "admin",
                        FullName = "Администратор",
                        Role = "Admin",
                        IsActive = true
                    };
                }

                UpdateAdminInfo();
                LoadUsers();

                if (UsersDataGrid != null)
                    UsersDataGrid.ItemsSource = _users;
                if (ProductsDataGrid != null)
                    ProductsDataGrid.ItemsSource = _products;
                if (OrdersDataGrid != null)
                    OrdersDataGrid.ItemsSource = _orders;
                if (CategoriesDataGrid != null)
                    CategoriesDataGrid.ItemsSource = _categories;
                if (SalesDetailsGrid != null)
                    SalesDetailsGrid.ItemsSource = _salesDetails;
                if (TopProductsList != null)
                    TopProductsList.ItemsSource = _topProducts;

                // Показываем раздел пользователей по умолчанию
                ShowUsersSection();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке окна: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateAdminInfo()
        {
            if (_currentUser != null)
            {
                if (AdminName != null)
                    AdminName.Text = _currentUser.FullName ?? "Администратор";

                if (AdminRole != null)
                    AdminRole.Text = "Системный администратор";
            }
        }

        // ========== КНОПКИ НА ГЛАВНУЮ И ВЫХОД ==========
        private void HomeBtn_Click(object sender, RoutedEventArgs e)
        {
            ShowUsersSection();
        }

        private void LogoutBtn_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Вы уверены, что хотите выйти из системы?", "Выход",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    this.Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при выходе: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // ========== МЕТОДЫ ПЕРЕКЛЮЧЕНИЯ РАЗДЕЛОВ ==========
        private void MenuButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is Button button && button.Tag is string section)
                {
                    ResetMenuButtons();
                    button.Background = new SolidColorBrush(Color.FromArgb(255, 128, 0, 32));
                    button.Foreground = Brushes.White;

                    if (section == "users")
                        ShowUsersSection();
                    else if (section == "products")
                        ShowProductsSection();
                    else if (section == "orders")
                        ShowOrdersSection();
                    else if (section == "categories")
                        ShowCategoriesSection();
                    else if (section == "reports")
                        ShowReportsSection();
                    else if (section == "add_product")
                        ShowAddProductIOSDialog();
                    else if (section == "quick_stats")
                        ShowQuickStatistics();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при переключении раздела: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ResetMenuButtons()
        {
            try
            {
                var buttons = new[] {
                    MenuUsersBtn, MenuProductsBtn, MenuOrdersBtn,
                    MenuCategoriesBtn, MenuReportsBtn, QuickAddProductBtn, QuickStatsBtn
                };

                var defaultColor = Color.FromArgb(255, 242, 242, 247);
                var textColor = Color.FromArgb(255, 128, 0, 32);

                foreach (var button in buttons)
                {
                    if (button != null)
                    {
                        button.Background = new SolidColorBrush(defaultColor);
                        button.Foreground = new SolidColorBrush(textColor);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка сброса кнопок меню: {ex.Message}");
            }
        }

        private void ShowUsersSection()
        {
            SetContentPanelsVisibility(UsersContentPanel);
            LoadUsers();
        }

        private void ShowProductsSection()
        {
            SetContentPanelsVisibility(ProductsContentPanel);
            LoadProducts();
        }

        private void ShowOrdersSection()
        {
            SetContentPanelsVisibility(OrdersContentPanel);
            LoadOrders("all");
        }

        private void ShowCategoriesSection()
        {
            SetContentPanelsVisibility(CategoriesContentPanel);
            LoadCategories();
        }

        private void ShowReportsSection()
        {
            SetContentPanelsVisibility(ReportsContentPanel);
            LoadReportStatistics();
            LoadSalesDetails();
            LoadTopProducts();
            LoadSalesByCategory();
            DrawSalesChart();
        }

        private void SetContentPanelsVisibility(Border visiblePanel)
        {
            try
            {
                if (visiblePanel == null) return;

                var panels = new[] {
                    UsersContentPanel, ProductsContentPanel, OrdersContentPanel,
                    CategoriesContentPanel, ReportsContentPanel
                };

                foreach (var panel in panels)
                {
                    if (panel != null)
                    {
                        panel.Visibility = Visibility.Collapsed;
                    }
                }

                visiblePanel.Visibility = Visibility.Visible;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка переключения панелей: {ex.Message}");
            }
        }

        // ========== РАЗДЕЛ ПОЛЬЗОВАТЕЛЕЙ ==========
        private void LoadAllUsers()
        {
            try
            {
                if (_users == null)
                    _users = new ObservableCollection<User>();

                _users.Clear();

                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    // Без условия IsActive
                    string query = @"
                SELECT Id, Username, FullName, Role, IsActive, Email, CreatedDate
                FROM Users 
                ORDER BY IsActive DESC, Role, Username";

                    using (var command = new SqlCommand(query, connection))
                    {
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var user = new User
                                {
                                    Id = reader.GetInt32(0),
                                    Username = reader.GetString(1),
                                    FullName = reader["FullName"] != DBNull.Value ? reader.GetString(2) : "",
                                    Role = reader.GetString(3),
                                    IsActive = reader.GetBoolean(4),
                                    Email = reader["Email"] != DBNull.Value ? reader.GetString(5) : "",
                                    CreatedDate = reader.GetDateTime(6)
                                };
                                _users.Add(user);
                            }
                        }
                    }
                }

                if (UsersDataGrid != null)
                {
                    UsersDataGrid.ItemsSource = null;
                    UsersDataGrid.ItemsSource = _users;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки всех пользователей: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadUsers()
        {
            try
            {
                if (_users == null)
                    _users = new ObservableCollection<User>();

                _users.Clear();

                // Используем прямую загрузку из базы
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    // Добавлено условие IsActive = 1
                    string query = @"
                SELECT Id, Username, FullName, Role, IsActive, Email, CreatedDate
                FROM Users 
                WHERE IsActive = 1
                ORDER BY Role, Username";

                    using (var command = new SqlCommand(query, connection))
                    {
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var user = new User
                                {
                                    Id = reader.GetInt32(0),
                                    Username = reader.GetString(1),
                                    FullName = reader["FullName"] != DBNull.Value ? reader.GetString(2) : "",
                                    Role = reader.GetString(3),
                                    IsActive = reader.GetBoolean(4),
                                    Email = reader["Email"] != DBNull.Value ? reader.GetString(5) : "",
                                    CreatedDate = reader.GetDateTime(6)
                                };
                                _users.Add(user);
                            }
                        }
                    }
                }

                if (UsersDataGrid != null)
                {
                    UsersDataGrid.ItemsSource = null;
                    UsersDataGrid.ItemsSource = _users;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки пользователей: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UsersSearchBox_GotFocus(object sender, RoutedEventArgs e)
        {
            if (UsersSearchBox != null && UsersSearchBox.Text == "Поиск пользователей...")
            {
                UsersSearchBox.Text = "";
                UsersSearchBox.Foreground = new SolidColorBrush(Colors.Black);
            }
        }

        private void UsersSearchBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (UsersSearchBox != null && string.IsNullOrWhiteSpace(UsersSearchBox.Text))
            {
                UsersSearchBox.Text = "Поиск пользователей...";
                UsersSearchBox.Foreground = new SolidColorBrush(Color.FromArgb(255, 199, 199, 204));
            }
        }

        private void UsersSearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (UsersSearchBox == null) return;

            string searchText = UsersSearchBox.Text.Trim().ToLower();

            if (searchText == "показать всех..." || searchText == "показать только активных...")
            {
                // При нажатии на подсказку показываем всех пользователей
                LoadAllUsers();
                return;
            }

            if (searchText == "поиск пользователей..." || string.IsNullOrEmpty(searchText))
            {
                LoadUsers(); // Только активные
                return;
            }

            var filteredUsers = _users.Where(u =>
                (!string.IsNullOrEmpty(u.Username) && u.Username.ToLower().Contains(searchText)) ||
                (!string.IsNullOrEmpty(u.FullName) && u.FullName.ToLower().Contains(searchText)) ||
                (!string.IsNullOrEmpty(u.Email) && u.Email.ToLower().Contains(searchText)) ||
                (!string.IsNullOrEmpty(u.Role) && u.Role.ToLower().Contains(searchText))).ToList();

            if (UsersDataGrid != null)
                UsersDataGrid.ItemsSource = new ObservableCollection<User>(filteredUsers);
        }

        private void RefreshUsersBtn_Click(object sender, RoutedEventArgs e)
        {
            LoadUsers();
        }

        private void EditUserBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag != null)
            {
                int userId = int.Parse(button.Tag.ToString());
                var user = _users.FirstOrDefault(u => u.Id == userId);

                if (user != null)
                {
                    ShowUserEditDialog(user);
                }
            }
        }

        private void DeleteUserBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag != null)
            {
                int userId = int.Parse(button.Tag.ToString());
                var user = _users.FirstOrDefault(u => u.Id == userId);

                if (user != null)
                {
                    // Проверяем, нельзя ли удалять администраторов
                    if (user.Role == "Admin" && user.Id != _currentUser.Id)
                    {
                        MessageBox.Show("Нельзя удалить другого администратора!", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    var result = MessageBox.Show($"Вы уверены, что хотите удалить пользователя {user.Username}?\n\n" +
                                               "⚠️ Пользователь будет помечен как неактивный и скроется из списка.",
                        "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);

                    if (result == MessageBoxResult.Yes)
                    {
                        try
                        {
                            // Обновляем статус через хранимую процедуру или прямой запрос
                            using (var connection = new SqlConnection(_connectionString))
                            {
                                connection.Open();
                                string query = "UPDATE Users SET IsActive = 0 WHERE Id = @UserId";

                                using (var command = new SqlCommand(query, connection))
                                {
                                    command.Parameters.AddWithValue("@UserId", userId);
                                    int rowsAffected = command.ExecuteNonQuery();

                                    if (rowsAffected > 0)
                                    {
                                        // Удаляем из коллекции
                                        _users.Remove(user);
                                        MessageBox.Show("Пользователь успешно удален (заблокирован)", "Успех",
                                            MessageBoxButton.OK, MessageBoxImage.Information);
                                    }
                                    else
                                    {
                                        MessageBox.Show("Не удалось удалить пользователя", "Ошибка",
                                            MessageBoxButton.OK, MessageBoxImage.Error);
                                    }
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Ошибка удаления пользователя: {ex.Message}", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
            }
        }

        // Обработчик для кнопки изменения роли в DataGrid
        private void ChangeUserRole_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag != null)
            {
                int userId = int.Parse(button.Tag.ToString());
                var user = _users.FirstOrDefault(u => u.Id == userId);

                if (user != null)
                {
                    ShowAdvancedRoleChangeDialog(user);
                }
            }
        }

        // Обработчик для кнопки блокировки/разблокировки
        private void ToggleUserStatus_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag != null)
            {
                int userId = int.Parse(button.Tag.ToString());
                var user = _users.FirstOrDefault(u => u.Id == userId);

                if (user != null)
                {
                    string action = user.IsActive ? "заблокировать" : "разблокировать";
                    var result = MessageBox.Show($"Вы уверены, что хотите {action} пользователя {user.Username}?",
                        $"Подтверждение {action}", MessageBoxButton.YesNo, MessageBoxImage.Question);

                    if (result == MessageBoxResult.Yes)
                    {
                        try
                        {
                            user.IsActive = !user.IsActive;
                            bool success = _userService.UpdateUser(user);

                            if (success)
                            {
                                string status = user.IsActive ? "разблокирован" : "заблокирован";
                                MessageBox.Show($"Пользователь {user.Username} успешно {status}",
                                    "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                                LoadUsers(); // Обновляем список
                            }
                            else
                            {
                                MessageBox.Show($"Не удалось изменить статус пользователя",
                                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                            }
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Ошибка изменения статуса: {ex.Message}",
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
            }
        }

        // Улучшенный диалог изменения роли
        private void ShowAdvancedRoleChangeDialog(User user)
        {
            try
            {
                var dialog = new Window
                {
                    Title = "Изменение прав пользователя",
                    Width = 500,
                    Height = 350,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    Owner = this,
                    Background = Brushes.White,
                    ResizeMode = ResizeMode.NoResize
                };

                var mainGrid = new Grid();
                mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                mainGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                mainGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

                // Заголовок
                var headerBorder = new Border
                {
                    Background = new SolidColorBrush(Color.FromArgb(255, 248, 249, 250)),
                    BorderBrush = new SolidColorBrush(Color.FromArgb(255, 222, 226, 230)),
                    BorderThickness = new Thickness(0, 0, 0, 1),
                    Padding = new Thickness(20)
                };

                var headerStack = new StackPanel();
                headerStack.Children.Add(new TextBlock
                {
                    Text = "👑 Изменение прав доступа",
                    FontSize = 18,
                    FontWeight = FontWeights.Bold,
                    Margin = new Thickness(0, 0, 0, 10)
                });

                headerStack.Children.Add(new TextBlock
                {
                    Text = $"Пользователь: {user.FullName} ({user.Username})",
                    FontSize = 14,
                    Margin = new Thickness(0, 0, 0, 5)
                });

                headerStack.Children.Add(new TextBlock
                {
                    Text = $"Текущая роль: {GetRoleDescription(user.Role)}",
                    FontSize = 14,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = GetRoleColor(user.Role)
                });

                headerBorder.Child = headerStack;
                Grid.SetRow(headerBorder, 0);

                // Основной контент
                var contentStack = new StackPanel
                {
                    Margin = new Thickness(20)
                };

                contentStack.Children.Add(new TextBlock
                {
                    Text = "Выберите новую роль:",
                    FontWeight = FontWeights.Bold,
                    Margin = new Thickness(0, 0, 0, 10)
                });

                var roleComboBox = new ComboBox
                {
                    Height = 40,
                    FontSize = 14,
                    Margin = new Thickness(0, 0, 0, 15)
                };

                // Только доступные роли
                roleComboBox.Items.Add("Admin");
                roleComboBox.Items.Add("Seller");
                roleComboBox.Items.Add("Client");
                roleComboBox.SelectedItem = user.Role;

                contentStack.Children.Add(roleComboBox);

                // Причина изменения
                var reasonLabel = new TextBlock
                {
                    Text = "Причина изменения (необязательно):",
                    Margin = new Thickness(0, 10, 0, 5)
                };
                contentStack.Children.Add(reasonLabel);

                var reasonTextBox = new TextBox
                {
                    Height = 60,
                    TextWrapping = TextWrapping.Wrap,
                    AcceptsReturn = true,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    FontSize = 14
                };
                contentStack.Children.Add(reasonTextBox);

                var contentScroll = new ScrollViewer
                {
                    Content = contentStack,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto
                };
                Grid.SetRow(contentScroll, 1);

                // Кнопки
                var buttonPanel = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(20, 10, 20, 20)
                };

                var cancelButton = new Button
                {
                    Content = "Отмена",
                    Width = 100,
                    Height = 35,
                    Margin = new Thickness(10, 0, 10, 0),
                    Background = new SolidColorBrush(Color.FromArgb(255, 108, 117, 125)),
                    Foreground = Brushes.White,
                    BorderThickness = new Thickness(0),
                    Cursor = Cursors.Hand
                };
                cancelButton.Click += (s, e) => dialog.Close();

                var saveButton = new Button
                {
                    Content = "Сохранить изменения",
                    Width = 180,
                    Height = 35,
                    Margin = new Thickness(10, 0, 10, 0),
                    Background = new SolidColorBrush(Color.FromArgb(255, 40, 167, 69)),
                    Foreground = Brushes.White,
                    BorderThickness = new Thickness(0),
                    FontWeight = FontWeights.SemiBold,
                    Cursor = Cursors.Hand
                };

                saveButton.Click += (s, e) =>
                {
                    try
                    {
                        string newRole = roleComboBox.SelectedItem?.ToString();
                        string reason = reasonTextBox.Text.Trim();

                        if (string.IsNullOrEmpty(newRole))
                        {
                            MessageBox.Show("Выберите новую роль", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }

                        if (newRole == user.Role)
                        {
                            MessageBox.Show("Роль не изменилась", "Информация",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                            dialog.Close();
                            return;
                        }

                        // Проверяем, не пытаемся ли изменить роль администратора
                        if (user.Role == "Admin" && user.Id != _currentUser.Id)
                        {
                            var confirmResult = MessageBox.Show(
                                "⚠️ ВНИМАНИЕ!\n\nВы изменяете роль другого администратора. Продолжить?",
                                "Подтверждение изменения роли администратора",
                                MessageBoxButton.YesNo, MessageBoxImage.Warning);

                            if (confirmResult != MessageBoxResult.Yes)
                                return;
                        }

                        // Обновляем роль через хранимую процедуру
                        using (var connection = new SqlConnection(_connectionString))
                        {
                            connection.Open();

                            string updateQuery = @"
                                UPDATE Users 
                                SET Role = @NewRole, 
                                CreatedDate = GETDATE()
                                WHERE Id = @UserId";

                            using (var command = new SqlCommand(updateQuery, connection))
                            {
                                command.Parameters.AddWithValue("@UserId", user.Id);
                                command.Parameters.AddWithValue("@NewRole", newRole);

                                int rowsAffected = command.ExecuteNonQuery();

                                if (rowsAffected > 0)
                                {
                                    // Обновляем данные в коллекции
                                    user.Role = newRole;

                                    MessageBox.Show($"✅ Роль пользователя успешно изменена!\n\n" +
                                                  $"Новая роль: {GetRoleDescription(newRole)}\n" +
                                                  $"Изменено: {_currentUser.FullName}\n" +
                                                  $"Дата: {DateTime.Now:dd.MM.yyyy HH:mm}",
                                        "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                                    dialog.Close();
                                    LoadUsers(); // Обновляем список
                                }
                                else
                                {
                                    MessageBox.Show("Не удалось изменить роль пользователя", "Ошибка",
                                        MessageBoxButton.OK, MessageBoxImage.Error);
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка изменения роли: {ex.Message}", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                };

                buttonPanel.Children.Add(cancelButton);
                buttonPanel.Children.Add(saveButton);
                Grid.SetRow(buttonPanel, 2);

                mainGrid.Children.Add(headerBorder);
                mainGrid.Children.Add(contentScroll);
                mainGrid.Children.Add(buttonPanel);

                dialog.Content = mainGrid;
                dialog.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при открытии диалога: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        // Вспомогательные методы для работы с ролями
        private string GetRoleIcon(string role)
        {
            if (role == "Admin")
                return "👑";
            else if (role == "Manager")
                return "👔";
            else if (role == "Seller")
                return "💼";
            else if (role == "Client")
                return "👤";
            else
                return "👤";
        }

        private string GetRoleDescription(string role)
        {
            if (role == "Admin")
                return "Администратор (полные права)";
            else if (role == "Seller")
                return "Продавец (оформление заказов)";
            else if (role == "Client")
                return "Клиент (только покупки)";
            else
                return role;
        }

        private SolidColorBrush GetRoleColor(string role)
        {
            if (role == "Admin")
                return new SolidColorBrush(Color.FromArgb(255, 220, 53, 69));
            else if (role == "Seller")
                return new SolidColorBrush(Color.FromArgb(255, 40, 167, 69));
            else if (role == "Client")
                return new SolidColorBrush(Color.FromArgb(255, 108, 117, 125));
            else
                return new SolidColorBrush(Colors.Black);
        }

        private StackPanel CreateRoleDescriptionItem(string title, string description, Color color)
        {
            var stackPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 0, 0, 8)
            };

            var roleIndicator = new Border
            {
                Width = 12,
                Height = 12,
                Background = new SolidColorBrush(color),
                CornerRadius = new CornerRadius(6),
                Margin = new Thickness(0, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Center
            };

            var textStack = new StackPanel();

            textStack.Children.Add(new TextBlock
            {
                Text = title,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 2)
            });

            textStack.Children.Add(new TextBlock
            {
                Text = description,
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromArgb(255, 108, 117, 125))
            });

            stackPanel.Children.Add(roleIndicator);
            stackPanel.Children.Add(textStack);

            return stackPanel;
        }

        private void ShowUserEditDialog(User user)
        {
            try
            {
                var dialog = new Window
                {
                    Title = "",
                    Width = 400,
                    Height = 500,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    Owner = this,
                    Background = new SolidColorBrush(Color.FromArgb(255, 242, 242, 247)),
                    WindowStyle = WindowStyle.None,
                    AllowsTransparency = true
                };

                // Главный контейнер
                var mainBorder = new Border
                {
                    CornerRadius = new CornerRadius(14),
                    Background = new SolidColorBrush(Color.FromArgb(255, 255, 255, 255)),
                    Margin = new Thickness(20),
                    Effect = new System.Windows.Media.Effects.DropShadowEffect
                    {
                        ShadowDepth = 0,
                        BlurRadius = 20,
                        Opacity = 0.1,
                        Color = Colors.Black
                    }
                };

                var mainGrid = new Grid();

                // Заголовок окна
                var headerBorder = new Border
                {
                    Height = 60,
                    Background = Brushes.Transparent,
                    VerticalAlignment = VerticalAlignment.Top,
                    BorderBrush = new SolidColorBrush(Color.FromArgb(255, 229, 229, 234)),
                    BorderThickness = new Thickness(0, 0, 0, 1)
                };

                var headerGrid = new Grid();
                headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                // Кнопка закрытия
                var closeBtn = new Button
                {
                    Content = "✕",
                    Width = 30,
                    Height = 30,
                    Background = Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    FontSize = 16,
                    Foreground = new SolidColorBrush(Color.FromArgb(255, 142, 142, 147)),
                    Margin = new Thickness(16, 0, 0, 0)
                };
                closeBtn.Click += (s, e2) => dialog.Close();
                Grid.SetColumn(closeBtn, 0);

                // Заголовок
                var titleText = new TextBlock
                {
                    Text = "👤 Редактирование",
                    FontSize = 20,
                    FontWeight = FontWeights.SemiBold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(titleText, 1);

                // Кнопка сохранения
                var saveBtn = new Button
                {
                    Content = "Сохранить",
                    Width = 100,
                    Height = 44,
                    Background = new SolidColorBrush(Color.FromArgb(255, 128, 0, 32)),
                    Foreground = Brushes.White,
                    BorderThickness = new Thickness(0),
                    FontSize = 16,
                    FontWeight = FontWeights.Medium,
                    Margin = new Thickness(0, 0, 16, 0),
                    Cursor = Cursors.Hand
                };
                Grid.SetColumn(saveBtn, 2);

                // Объявляем переменные заранее
                var fullNameTextBox = new TextBox
                {
                    Text = user.FullName,
                    Background = new SolidColorBrush(Color.FromArgb(255, 242, 242, 247)),
                    Foreground = new SolidColorBrush(Colors.Black),
                    BorderThickness = new Thickness(0),
                    FontSize = 16,
                    Padding = new Thickness(12),
                    Height = 44
                };
                var userNameTextBox = new TextBox
                {
                    Text = user.Username,
                    Background = new SolidColorBrush(Color.FromArgb(255, 242, 242, 247)),
                    Foreground = new SolidColorBrush(Colors.Black),
                    BorderThickness = new Thickness(0),
                    FontSize = 16,
                    Padding = new Thickness(12),
                    Height = 44
                };
                var emailTextBox = new TextBox
                {
                    Text = user.Email,
                    Background = new SolidColorBrush(Color.FromArgb(255, 242, 242, 247)),
                    Foreground = new SolidColorBrush(Colors.Black),
                    BorderThickness = new Thickness(0),
                    FontSize = 16,
                    Padding = new Thickness(12),
                    Height = 44
                };

                // Обработчик сохранения
                saveBtn.Click += (s, e2) =>
                {
                    try
                    {
                        if (fullNameTextBox == null || emailTextBox == null || userNameTextBox == null)
                        {
                            MessageBox.Show("Ошибка инициализации полей", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }

                        // Обновляем данные пользователя
                        user.FullName = fullNameTextBox.Text;
                        user.Email = emailTextBox.Text;
                        user.Username = userNameTextBox.Text;

                        bool success = _userService.UpdateUser(user);
                        if (success)
                        {
                            MessageBox.Show("Пользователь успешно обновлен", "Успех",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                            dialog.Close();
                            LoadUsers();
                        }
                        else
                        {
                            MessageBox.Show("Не удалось обновить пользователя", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка обновления пользователя: {ex.Message}", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                };

                // Стиль для кнопки сохранения
                var saveBtnTemplate = new ControlTemplate(typeof(Button));
                var saveBtnBorder = new FrameworkElementFactory(typeof(Border));
                saveBtnBorder.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
                saveBtnBorder.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
                saveBtnBorder.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));

                var saveBtnContent = new FrameworkElementFactory(typeof(ContentPresenter));
                saveBtnContent.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
                saveBtnContent.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);

                saveBtnBorder.AppendChild(saveBtnContent);
                saveBtnTemplate.VisualTree = saveBtnBorder;

                // Исправленные триггеры
                var saveBtnTrigger = new Trigger { Property = Button.IsMouseOverProperty, Value = true };

                saveBtnTemplate.Triggers.Add(saveBtnTrigger);
                saveBtn.Template = saveBtnTemplate;

                headerGrid.Children.Add(closeBtn);
                headerGrid.Children.Add(titleText);
                headerGrid.Children.Add(saveBtn);
                headerBorder.Child = headerGrid;

                // Контент
                var scrollViewer = new ScrollViewer
                {
                    Margin = new Thickness(0, 60, 0, 0)
                };

                var contentStack = new StackPanel
                {
                    Margin = new Thickness(16)
                };

                // Поля формы
                // Личные данные
                var dataCard = CreateIOSCard("📝 Личные данные");
                var dataBorder = dataCard.Child as StackPanel;
                if (dataBorder != null)
                {
                    var dataStack = new StackPanel();
                    // Полное имя
                    var fullNameField = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                    fullNameField.Children.Add(new TextBlock
                    {
                        Text = "Полное имя",
                        FontWeight = FontWeights.Medium,
                        Margin = new Thickness(0, 0, 0, 4)
                    });

                    fullNameField.Children.Add(fullNameTextBox);

                    dataBorder.Children.Add(fullNameField);

                    // Логин
                    var userNameField = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                    userNameField.Children.Add(new TextBlock
                    {
                        Text = "Логин",
                        FontWeight = FontWeights.Medium,
                        Margin = new Thickness(0, 0, 0, 4)
                    });

                    userNameField.Children.Add(userNameTextBox);

                    dataBorder.Children.Add(userNameField);
                }
                contentStack.Children.Add(dataCard);


                // Контакты
                var contactsCard = CreateIOSCard("📱 Контакты");
                var contactsBorder = contactsCard.Child as StackPanel;
                if (contactsBorder != null)
                {
                    var contactsStack = new StackPanel();
                    // Email
                    var emailField = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                    emailField.Children.Add(new TextBlock
                    {
                        Text = "Email",
                        FontWeight = FontWeights.Medium,
                        Margin = new Thickness(0, 0, 0, 4)
                    });

                    emailField.Children.Add(emailTextBox);

                    contactsBorder.Children.Add(emailField);
                }
                contentStack.Children.Add(contactsCard);

                // Устанавливаем содержимое ScrollViewer
                scrollViewer.Content = contentStack;

                // Добавляем элементы в основной Grid
                mainGrid.Children.Add(headerBorder);
                mainGrid.Children.Add(scrollViewer);

                // Устанавливаем основной элемент управления в Border
                mainBorder.Child = mainGrid;

                // Устанавливаем содержимое диалогового окна
                dialog.Content = mainBorder;

                // Обработчик перетаскивания окна
                dialog.MouseLeftButtonDown += (s, e2) =>
                {
                    try
                    {
                        dialog.DragMove();
                    }
                    catch { }
                };

                // Показываем диалоговое окно
                dialog.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при создании диалога: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ========== РАЗДЕЛ ТОВАРОВ ==========
        private void LoadProducts()
        {
            try
            {
                if (_products == null)
                    _products = new ObservableCollection<Product>();

                _products.Clear();

                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string query = @"
                SELECT 
                    p.Id,
                    p.SKU,
                    p.Name,
                    p.CategoryId,
                    c.Name as CategoryName,
                    p.Description,
                    p.Price,
                    p.Stock,
                    p.Size,
                    p.Color,
                    p.Brand,
                    p.Material,
                    p.IsAvailable,
                    p.IsNew,
                    p.CreatedDate
                FROM Products p
                LEFT JOIN Categories c ON p.CategoryId = c.Id
                ORDER BY p.Name";

                    using (var command = new SqlCommand(query, connection))
                    {
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var product = new Product
                                {
                                    Id = reader.GetInt32(0),
                                    SKU = reader.GetString(1),
                                    Name = reader.GetString(2),
                                    CategoryId = reader["CategoryId"] != DBNull.Value ? (int?)reader.GetInt32(3) : null,
                                    Category = reader["CategoryName"] != DBNull.Value ? reader.GetString(4) : "Без категории",
                                    Description = reader["Description"] != DBNull.Value ? reader.GetString(5) : "",
                                    Price = reader.GetDecimal(6),
                                    Stock = reader.GetInt32(7),
                                    Size = reader["Size"] != DBNull.Value ? reader.GetString(8) : "",
                                    Color = reader["Color"] != DBNull.Value ? reader.GetString(9) : "",
                                    Brand = reader["Brand"] != DBNull.Value ? reader.GetString(10) : "",
                                    Material = reader["Material"] != DBNull.Value ? reader.GetString(11) : "",
                                    IsAvailable = reader.GetBoolean(12),
                                    IsNew = reader.GetBoolean(13),
                                    CreatedDate = reader.GetDateTime(14)
                                };
                                _products.Add(product);
                            }
                        }
                    }
                }

                if (ProductsDataGrid != null)
                {
                    ProductsDataGrid.ItemsSource = null;
                    ProductsDataGrid.ItemsSource = _products;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки товаров: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ProductsSearchBox_GotFocus(object sender, RoutedEventArgs e)
        {
            if (ProductsSearchBox != null && ProductsSearchBox.Text == "Поиск товаров...")
            {
                ProductsSearchBox.Text = "";
                ProductsSearchBox.Foreground = new SolidColorBrush(Colors.Black);
            }
        }

        private void ProductsSearchBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (ProductsSearchBox != null && string.IsNullOrWhiteSpace(ProductsSearchBox.Text))
            {
                ProductsSearchBox.Text = "Поиск товаров...";
                ProductsSearchBox.Foreground = new SolidColorBrush(Color.FromArgb(255, 199, 199, 204));
            }
        }

        private void ProductsSearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (ProductsSearchBox == null) return;

            string searchText = ProductsSearchBox.Text.Trim().ToLower();

            if (searchText == "поиск товаров..." || string.IsNullOrEmpty(searchText))
            {
                LoadProducts();
                return;
            }

            if (_products == null || _products.Count == 0)
            {
                LoadProducts();
                return;
            }

            var filteredProducts = _products.Where(p =>
                (!string.IsNullOrEmpty(p.Name) && p.Name.ToLower().Contains(searchText)) ||
                (!string.IsNullOrEmpty(p.SKU) && p.SKU.ToLower().Contains(searchText)) ||
                (!string.IsNullOrEmpty(p.Brand) && p.Brand.ToLower().Contains(searchText)) ||
                (!string.IsNullOrEmpty(p.Category) && p.Category.ToLower().Contains(searchText))).ToList();

            if (ProductsDataGrid != null)
                ProductsDataGrid.ItemsSource = new ObservableCollection<Product>(filteredProducts);
        }

        private void RefreshProductsBtn_Click(object sender, RoutedEventArgs e)
        {
            LoadProducts();
        }

        private void EditProductBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag != null)
            {
                int productId = int.Parse(button.Tag.ToString());
                var product = _products.FirstOrDefault(p => p.Id == productId);

                if (product != null)
                {
                    // Используйте упрощенный диалог
                    ShowSimpleEditDialog(product);
                }
            }
        }
        private void ShowSimpleEditDialog(Product product)
        {
            try
            {
                var dialog = new Window
                {
                    Title = $"Редактирование товара: {product.Name}",
                    Width = 500,
                    Height = 600,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    Owner = this,
                    Background = Brushes.White
                };

                var grid = new Grid();
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

                // Заголовок
                var header = new TextBlock
                {
                    Text = $"Редактирование товара: {product.Name}",
                    FontSize = 18,
                    FontWeight = FontWeights.Bold,
                    Margin = new Thickness(20),
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                Grid.SetRow(header, 0);

                // Поля для редактирования
                var stackPanel = new StackPanel
                {
                    Margin = new Thickness(20)
                };

                stackPanel.Children.Add(new TextBlock { Text = "Название:", Margin = new Thickness(0, 10, 0, 5) });
                var nameTextBox = new TextBox
                {
                    Text = product.Name,
                    FontSize = 14,
                    Height = 30,
                    Margin = new Thickness(0, 0, 0, 10)
                };
                stackPanel.Children.Add(nameTextBox);

                stackPanel.Children.Add(new TextBlock { Text = "Цена:", Margin = new Thickness(0, 10, 0, 5) });
                var priceTextBox = new TextBox
                {
                    Text = product.Price.ToString(),
                    FontSize = 14,
                    Height = 30,
                    Margin = new Thickness(0, 0, 0, 10)
                };
                stackPanel.Children.Add(priceTextBox);

                stackPanel.Children.Add(new TextBlock { Text = "Количество:", Margin = new Thickness(0, 10, 0, 5) });
                var stockTextBox = new TextBox
                {
                    Text = product.Stock.ToString(),
                    FontSize = 14,
                    Height = 30,
                    Margin = new Thickness(0, 0, 0, 10)
                };
                stackPanel.Children.Add(stockTextBox);

                var scrollViewer = new ScrollViewer
                {
                    Content = stackPanel,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto
                };
                Grid.SetRow(scrollViewer, 1);

                // Кнопки
                var buttonPanel = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 0, 0, 20)
                };

                var saveButton = new Button
                {
                    Content = "Сохранить",
                    Width = 120,
                    Height = 40,
                    Margin = new Thickness(5),
                    Background = Brushes.Green,
                    Foreground = Brushes.White,
                    FontWeight = FontWeights.Bold
                };

                var cancelButton = new Button
                {
                    Content = "Отмена",
                    Width = 120,
                    Height = 40,
                    Margin = new Thickness(5),
                    Background = Brushes.Red,
                    Foreground = Brushes.White,
                    FontWeight = FontWeights.Bold
                };

                saveButton.Click += (s, e) =>
                {
                    try
                    {
                        product.Name = nameTextBox.Text;
                        product.Price = decimal.Parse(priceTextBox.Text);
                        product.Stock = int.Parse(stockTextBox.Text);
                        product.IsAvailable = product.Stock > 0;

                        bool success = _productService.UpdateProduct(product);
                        if (success)
                        {
                            MessageBox.Show("Товар обновлен!", "Успех",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                            dialog.Close();
                            LoadProducts(); // Обновляем список
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                };

                cancelButton.Click += (s, e) => dialog.Close();

                buttonPanel.Children.Add(saveButton);
                buttonPanel.Children.Add(cancelButton);
                Grid.SetRow(buttonPanel, 2);

                grid.Children.Add(header);
                grid.Children.Add(scrollViewer);
                grid.Children.Add(buttonPanel);

                dialog.Content = grid;
                dialog.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка открытия диалога: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void DeleteProductBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag != null)
            {
                int productId = int.Parse(button.Tag.ToString());
                var product = _products.FirstOrDefault(p => p.Id == productId);

                if (product != null)
                {
                    var result = MessageBox.Show($"Вы уверены, что хотите удалить товар {product.Name}?",
                        "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);

                    if (result == MessageBoxResult.Yes)
                    {
                        try
                        {
                            bool success = _productService.DeleteProduct(productId);
                            if (success)
                            {
                                _products.Remove(product);
                                MessageBox.Show("Товар успешно удален", "Успех",
                                    MessageBoxButton.OK, MessageBoxImage.Information);
                            }
                            else
                            {
                                MessageBox.Show("Не удалось удалить товар", "Ошибка",
                                    MessageBoxButton.OK, MessageBoxImage.Error);
                            }
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Ошибка удаления товара: {ex.Message}", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
            }
        }

        // ========== IOS СТИЛИЗОВАННЫЕ КОМПОНЕНТЫ ==========
        private Border CreateIOSCard(string title)
        {
            var card = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(255, 255, 255, 255)),
                CornerRadius = new CornerRadius(14),
                Margin = new Thickness(0, 0, 0, 12),
                Padding = new Thickness(16),
                Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    ShadowDepth = 0,
                    BlurRadius = 20,
                    Opacity = 0.1,
                    Color = Colors.Black
                }
            };

            var cardStack = new StackPanel();

            var titleText = new TextBlock
            {
                Text = title,
                FontSize = 17,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Colors.Black),
                Margin = new Thickness(0, 0, 0, 12)
            };

            cardStack.Children.Add(titleText);

            card.Child = cardStack;
            return card;
        }

        private TextBox CreateIOSTextBox(string initialText)
        {
            var textBox = new TextBox
            {
                Background = new SolidColorBrush(Color.FromArgb(255, 242, 242, 247)),
                Foreground = new SolidColorBrush(Colors.Black),
                BorderThickness = new Thickness(0),
                FontSize = 16,
                Padding = new Thickness(12),
                Height = 44,
                Text = initialText
            };

            var template = new ControlTemplate(typeof(TextBox));

            var border = new FrameworkElementFactory(typeof(Border));
            border.Name = "border";
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(TextBox.BackgroundProperty));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));

            var scrollViewer = new FrameworkElementFactory(typeof(ScrollViewer));
            scrollViewer.SetValue(ScrollViewer.MarginProperty, new TemplateBindingExtension(TextBox.PaddingProperty));
            scrollViewer.Name = "PART_ContentHost";

            border.AppendChild(scrollViewer);
            template.VisualTree = border;

            var trigger = new Trigger { Property = TextBox.IsMouseOverProperty, Value = true };
            trigger.Setters.Add(new Setter(Border.BackgroundProperty,
                new SolidColorBrush(Color.FromArgb(255, 229, 229, 234)))
            { TargetName = "border" });

            template.Triggers.Add(trigger);
            textBox.Template = template;

            return textBox;
        }

        private ComboBox CreateIOSComboBox()
        {
            var comboBox = new ComboBox
            {
                Background = new SolidColorBrush(Color.FromArgb(255, 242, 242, 247)),
                Foreground = new SolidColorBrush(Colors.Black),
                BorderThickness = new Thickness(0),
                FontSize = 16,
                Height = 44,
                Padding = new Thickness(12)
            };

            var template = new ControlTemplate(typeof(ComboBox));
            var border = new FrameworkElementFactory(typeof(Border));
            border.Name = "border";
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(ComboBox.BackgroundProperty));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));

            var grid = new FrameworkElementFactory(typeof(Grid));

            var column1 = new FrameworkElementFactory(typeof(ColumnDefinition));
            column1.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
            var column2 = new FrameworkElementFactory(typeof(ColumnDefinition));
            column2.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);

            var columns = new FrameworkElementFactory(typeof(ColumnDefinitionCollection));
            columns.AppendChild(column1);
            columns.AppendChild(column2);
            grid.AppendChild(columns);

            var content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(Grid.ColumnProperty, 0);
            content.SetValue(ContentPresenter.ContentProperty,
                new TemplateBindingExtension(ComboBox.SelectionBoxItemProperty));
            content.SetValue(ContentPresenter.MarginProperty,
                new TemplateBindingExtension(ComboBox.PaddingProperty));
            content.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);

            var arrow = new FrameworkElementFactory(typeof(TextBlock));
            arrow.SetValue(Grid.ColumnProperty, 1);
            arrow.SetValue(TextBlock.TextProperty, "▼");
            arrow.SetValue(TextBlock.FontSizeProperty, 10.0);
            arrow.SetValue(TextBlock.ForegroundProperty,
                new SolidColorBrush(Color.FromArgb(255, 142, 142, 147)));
            arrow.SetValue(TextBlock.VerticalAlignmentProperty, VerticalAlignment.Center);
            arrow.SetValue(TextBlock.MarginProperty, new Thickness(0, 0, 12, 0));

            grid.AppendChild(content);
            grid.AppendChild(arrow);
            border.AppendChild(grid);
            template.VisualTree = border;

            var trigger1 = new Trigger { Property = ComboBox.IsMouseOverProperty, Value = true };
            trigger1.Setters.Add(new Setter(Border.BackgroundProperty,
                new SolidColorBrush(Color.FromArgb(255, 229, 229, 234)))
            { TargetName = "border" });

            var trigger2 = new Trigger { Property = ComboBox.IsDropDownOpenProperty, Value = true };
            trigger2.Setters.Add(new Setter(Border.BackgroundProperty,
                new SolidColorBrush(Color.FromArgb(255, 229, 229, 234)))
            { TargetName = "border" });

            template.Triggers.Add(trigger1);
            template.Triggers.Add(trigger2);

            comboBox.Template = template;

            return comboBox;
        }

        // ========== ДОБАВЛЕНИЕ ТОВАРА (IOS СТИЛЬ) ==========
        private void ShowAddProductIOSDialog()
        {
            try
            {
                var dialog = new Window
                {
                    Title = "Добавление товара",
                    Width = 500,
                    Height = 650,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    Owner = this,
                    Background = Brushes.White,
                    WindowStyle = WindowStyle.None,
                    AllowsTransparency = true
                };

                // Главный контейнер
                var mainBorder = new Border
                {
                    CornerRadius = new CornerRadius(14),
                    Background = new SolidColorBrush(Color.FromArgb(255, 255, 255, 255)),
                    Margin = new Thickness(20),
                    Effect = new System.Windows.Media.Effects.DropShadowEffect
                    {
                        ShadowDepth = 0,
                        BlurRadius = 20,
                        Opacity = 0.1,
                        Color = Colors.Black
                    }
                };

                var mainGrid = new Grid();

                // Заголовок окна
                var headerBorder = new Border
                {
                    Height = 60,
                    Background = new SolidColorBrush(Color.FromArgb(255, 242, 242, 247)),
                    VerticalAlignment = VerticalAlignment.Top,
                    BorderBrush = new SolidColorBrush(Color.FromArgb(255, 229, 229, 234)),
                    BorderThickness = new Thickness(0, 0, 0, 1)
                };

                var headerGrid = new Grid();
                headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                // Кнопка закрытия
                var closeBtn = new Button
                {
                    Content = "✕",
                    Width = 30,
                    Height = 30,
                    Background = Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    FontSize = 16,
                    Foreground = new SolidColorBrush(Color.FromArgb(255, 142, 142, 147)),
                    Margin = new Thickness(16, 0, 0, 0)
                };
                closeBtn.Click += (s, e2) => dialog.Close();
                Grid.SetColumn(closeBtn, 0);

                // Заголовок
                var titleText = new TextBlock
                {
                    Text = "🛍️ Добавить товар",
                    FontSize = 20,
                    FontWeight = FontWeights.SemiBold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(titleText, 1);

                // Кнопка сохранения
                var saveBtn = new Button
                {
                    Content = "Готово",
                    Width = 100,
                    Height = 44,
                    Background = new SolidColorBrush(Color.FromArgb(255, 128, 0, 32)),
                    Foreground = Brushes.White,
                    BorderThickness = new Thickness(0),
                    FontSize = 16,
                    FontWeight = FontWeights.Medium,
                    Margin = new Thickness(0, 0, 16, 0),
                    Cursor = Cursors.Hand
                };
                Grid.SetColumn(saveBtn, 2);

                headerGrid.Children.Add(closeBtn);
                headerGrid.Children.Add(titleText);
                headerGrid.Children.Add(saveBtn);
                headerBorder.Child = headerGrid;


                // Контент
                var scrollViewer = new ScrollViewer
                {
                    Margin = new Thickness(0, 60, 0, 0),
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto
                };

                var contentStack = new StackPanel
                {
                    Margin = new Thickness(16, 16, 16, 20)
                };

                // Поля формы
                var nameTextBox = new TextBox
                {
                    Background = new SolidColorBrush(Color.FromArgb(255, 242, 242, 247)),
                    Foreground = new SolidColorBrush(Colors.Black),
                    BorderThickness = new Thickness(0),
                    FontSize = 16,
                    Padding = new Thickness(12),
                    Height = 44
                };
                var priceTextBox = new TextBox
                {
                    Background = new SolidColorBrush(Color.FromArgb(255, 242, 242, 247)),
                    Foreground = new SolidColorBrush(Colors.Black),
                    BorderThickness = new Thickness(0),
                    FontSize = 16,
                    Padding = new Thickness(12),
                    Height = 44
                };
                var stockTextBox = new TextBox
                {
                    Background = new SolidColorBrush(Color.FromArgb(255, 242, 242, 247)),
                    Foreground = new SolidColorBrush(Colors.Black),
                    BorderThickness = new Thickness(0),
                    FontSize = 16,
                    Padding = new Thickness(12),
                    Height = 44
                };
                var categoryComboBox = new ComboBox
                {
                    Background = new SolidColorBrush(Color.FromArgb(255, 242, 242, 247)),
                    Foreground = new SolidColorBrush(Colors.Black),
                    BorderThickness = new Thickness(0),
                    FontSize = 16,
                    Height = 44,
                    Padding = new Thickness(12)
                };
                var brandTextBox = new TextBox
                {
                    Background = new SolidColorBrush(Color.FromArgb(255, 242, 242, 247)),
                    Foreground = new SolidColorBrush(Colors.Black),
                    BorderThickness = new Thickness(0),
                    FontSize = 16,
                    Padding = new Thickness(12),
                    Height = 44
                };
                var sizeTextBox = new TextBox
                {
                    Background = new SolidColorBrush(Color.FromArgb(255, 242, 242, 247)),
                    Foreground = new SolidColorBrush(Colors.Black),
                    BorderThickness = new Thickness(0),
                    FontSize = 16,
                    Padding = new Thickness(12),
                    Height = 44
                };
                var colorTextBox = new TextBox
                {
                    Background = new SolidColorBrush(Color.FromArgb(255, 242, 242, 247)),
                    Foreground = new SolidColorBrush(Colors.Black),
                    BorderThickness = new Thickness(0),
                    FontSize = 16,
                    Padding = new Thickness(12),
                    Height = 44
                };
                var materialTextBox = new TextBox
                {
                    Background = new SolidColorBrush(Color.FromArgb(255, 242, 242, 247)),
                    Foreground = new SolidColorBrush(Colors.Black),
                    BorderThickness = new Thickness(0),
                    FontSize = 16,
                    Padding = new Thickness(12),
                    Height = 44
                };
                 
                // Основные данные
                var mainsCard = CreateIOSCard("📝 Основная информация");
                var mainsBorder = mainsCard.Child as StackPanel;
                if (mainsBorder != null)
                {
                    var mainsStack = new StackPanel();
                    // Название
                    var nameField = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                    nameField.Children.Add(new TextBlock
                    {
                        Text = "Название товара",
                        FontWeight = FontWeights.Medium,
                        Margin = new Thickness(0, 0, 0, 4)
                    });
                    nameField.Children.Add(nameTextBox);
                    mainsBorder.Children.Add(nameField);

                    // Цена
                    var priceField = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                    priceField.Children.Add(new TextBlock
                    {
                        Text = "Цена (₽)",
                        FontWeight = FontWeights.Medium,
                        Margin = new Thickness(0, 0, 0, 4)
                    });
                    priceTextBox.InputScope = new InputScope { Names = { new InputScopeName { NameValue = InputScopeNameValue.Number } } };
                    priceField.Children.Add(priceTextBox);
                    mainsBorder.Children.Add(priceField);

                    //Количество
                    var stockField = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                    stockField.Children.Add(new TextBlock
                    {
                        Text = "Количество на складе",
                        FontWeight = FontWeights.Medium,
                        Margin = new Thickness(0, 0, 0, 4)
                    });
                    stockTextBox.InputScope = new InputScope { Names = { new InputScopeName { NameValue = InputScopeNameValue.Number } } };
                    stockField.Children.Add(stockTextBox);
                    mainsBorder.Children.Add(stockField);

                }
                contentStack.Children.Add(mainsCard);
                scrollViewer.Content = contentStack;

                // Категория
                var categoryCard = CreateIOSCard("🏷️ Категория");
                var categoryBorder = categoryCard.Child as StackPanel;
                if (categoryBorder != null)
                {
                    var categoryStack = new StackPanel();
                    // Категория
                    var categoryField = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                    categoryField.Children.Add(new TextBlock
                    {
                        Text = "Категория",
                        FontWeight = FontWeights.Medium,
                        Margin = new Thickness(0, 0, 0, 4)
                    });

                    // Загружаем категории
                    var categories = _productService.GetAllCategories();
                    categoryComboBox.Items.Clear();
                    foreach (var category in categories)
                    {
                        categoryComboBox.Items.Add(category);
                    }
                    if (categoryComboBox.Items.Count > 0)
                        categoryComboBox.SelectedIndex = 0;

                    categoryField.Children.Add(categoryComboBox);
                    categoryBorder.Children.Add(categoryField);

                }
                contentStack.Children.Add(categoryCard);
                scrollViewer.Content = contentStack;

                // Дополнительная информация
                var detailsCard = CreateIOSCard("📋 Детали товара");
                var detailsBorder = detailsCard.Child as StackPanel;
                if (detailsBorder != null)
                {
                    var detailsStack = new StackPanel();
                    // Бренд
                    var brandField = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                    brandField.Children.Add(new TextBlock
                    {
                        Text = "Бренд",
                        FontWeight = FontWeights.Medium,
                        Margin = new Thickness(0, 0, 0, 4)
                    });
                    brandField.Children.Add(brandTextBox);
                    detailsBorder.Children.Add(brandField);

                    // Размер
                    var sizeField = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                    sizeField.Children.Add(new TextBlock
                    {
                        Text = "Размер",
                        FontWeight = FontWeights.Medium,
                        Margin = new Thickness(0, 0, 0, 4)
                    });
                    sizeField.Children.Add(sizeTextBox);
                    detailsBorder.Children.Add(sizeField);

                    // Цвет
                    var colorField = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                    colorField.Children.Add(new TextBlock
                    {
                        Text = "Цвет",
                        FontWeight = FontWeights.Medium,
                        Margin = new Thickness(0, 0, 0, 4)
                    });
                    colorField.Children.Add(colorTextBox);
                    detailsBorder.Children.Add(colorField);

                    // Материал
                    var materialField = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                    materialField.Children.Add(new TextBlock
                    {
                        Text = "Материал",
                        FontWeight = FontWeights.Medium,
                        Margin = new Thickness(0, 0, 0, 4)
                    });
                    materialField.Children.Add(materialTextBox);
                    detailsBorder.Children.Add(materialField);
                }
                contentStack.Children.Add(detailsCard);
                scrollViewer.Content = contentStack;

                // Обработчик сохранения
                saveBtn.Click += (s, e2) =>
                {
                    try
                    {
                        // Валидация
                        if (string.IsNullOrWhiteSpace(nameTextBox.Text))
                        {
                            MessageBox.Show("Введите название товара", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }

                        if (!decimal.TryParse(priceTextBox.Text, out decimal price) || price <= 0)
                        {
                            MessageBox.Show("Введите корректную цену", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }

                        if (!int.TryParse(stockTextBox.Text, out int stock) || stock < 0)
                        {
                            MessageBox.Show("Введите корректное количество", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }

                        // Создаем новый товар
                        var newProduct = new Product
                        {
                            Name = nameTextBox.Text.Trim(),
                            SKU = _productService.GenerateNewSKU(),
                            Price = price,
                            Stock = stock,
                            Category = categoryComboBox.SelectedItem?.ToString() ?? "Без категории",
                            Brand = brandTextBox.Text.Trim(),
                            Size = sizeTextBox.Text.Trim(),
                            Color = colorTextBox.Text.Trim(),
                            Material = materialTextBox.Text.Trim(),
                            IsAvailable = stock > 0,
                            IsNew = true,
                            CreatedDate = DateTime.Now
                        };

                        // Добавляем товар через сервис
                        int newProductId = _productService.AddProduct(newProduct);

                        if (newProductId > 0)
                        {
                            newProduct.Id = newProductId;

                            // Загружаем полную информацию о товаре с CategoryName
                            var fullProduct = _productService.GetProductById(newProductId);
                            if (fullProduct != null)
                            {
                                newProduct.Category = fullProduct.Category;
                            }

                            _products.Add(newProduct);

                            // Обновляем DataGrid
                            ProductsDataGrid.ItemsSource = null;
                            ProductsDataGrid.ItemsSource = _products;

                            MessageBox.Show($"Товар успешно добавлен! ID: {newProductId}", "Успех",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                            dialog.Close();
                        }
                        else
                        {
                            MessageBox.Show("Не удалось добавить товар", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка при добавлении товара: {ex.Message}", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                };

                // Стиль для кнопки сохранения
                var saveBtnTemplate = new ControlTemplate(typeof(Button));
                var saveBtnBorder = new FrameworkElementFactory(typeof(Border));
                saveBtnBorder.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
                saveBtnBorder.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
                saveBtnBorder.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));

                var saveBtnContent = new FrameworkElementFactory(typeof(ContentPresenter));
                saveBtnContent.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
                saveBtnContent.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);

                saveBtnBorder.AppendChild(saveBtnContent);
                saveBtnTemplate.VisualTree = saveBtnBorder;

                var saveBtnTrigger = new Trigger { Property = Button.IsMouseOverProperty, Value = true };

                saveBtnTemplate.Triggers.Add(saveBtnTrigger);
                saveBtn.Template = saveBtnTemplate;

                mainGrid.Children.Add(headerBorder);
                mainGrid.Children.Add(scrollViewer);

                mainBorder.Child = mainGrid;
                dialog.Content = mainBorder;

                // Обработчик перетаскивания окна
                dialog.MouseLeftButtonDown += (s, e2) =>
                {
                    try
                    {
                        dialog.DragMove();
                    }
                    catch { }
                };

                dialog.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при открытии диалога: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ========== РЕДАКТИРОВАНИЕ ТОВАРА (IOS СТИЛЬ) ==========
        private void ShowEditProductIOSDialog(Product product)
        {
            try
            {
                var dialog = new Window
                {
                    Title = "Редактирование товара",
                    Width = 500,
                    Height = 650,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    Owner = this,
                    Background = Brushes.White,
                    WindowStyle = WindowStyle.None,
                    AllowsTransparency = true
                };

                // Главный контейнер
                var mainBorder = new Border
                {
                    CornerRadius = new CornerRadius(14),
                    Background = new SolidColorBrush(Color.FromArgb(255, 255, 255, 255)),
                    Margin = new Thickness(20),
                    Effect = new System.Windows.Media.Effects.DropShadowEffect
                    {
                        ShadowDepth = 0,
                        BlurRadius = 20,
                        Opacity = 0.1,
                        Color = Colors.Black
                    }
                };

                var mainGrid = new Grid();

                // Заголовок окна
                var headerBorder = new Border
                {
                    Height = 60,
                    Background = new SolidColorBrush(Color.FromArgb(255, 242, 242, 247)),
                    VerticalAlignment = VerticalAlignment.Top,
                    BorderBrush = new SolidColorBrush(Color.FromArgb(255, 229, 229, 234)),
                    BorderThickness = new Thickness(0, 0, 0, 1)
                };

                var headerGrid = new Grid();
                headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                // Кнопка закрытия
                var closeBtn = new Button
                {
                    Content = "✕",
                    Width = 30,
                    Height = 30,
                    Background = Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    FontSize = 16,
                    Foreground = new SolidColorBrush(Color.FromArgb(255, 142, 142, 147)),
                    Margin = new Thickness(16, 0, 0, 0)
                };
                closeBtn.Click += (s, e2) => dialog.Close();
                Grid.SetColumn(closeBtn, 0);

                // Заголовок
                var titleText = new TextBlock
                {
                    Text = "✏️ Редактировать товар",
                    FontSize = 20,
                    FontWeight = FontWeights.SemiBold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(titleText, 1);

                // Кнопка сохранения
                var saveBtn = new Button
                {
                    Content = "Сохранить",
                    Width = 100,
                    Height = 44,
                    Background = new SolidColorBrush(Color.FromArgb(255, 128, 0, 32)),
                    Foreground = Brushes.White,
                    BorderThickness = new Thickness(0),
                    FontSize = 16,
                    FontWeight = FontWeights.Medium,
                    Margin = new Thickness(0, 0, 16, 0),
                    Cursor = Cursors.Hand
                };
                Grid.SetColumn(saveBtn, 2);

                headerGrid.Children.Add(closeBtn);
                headerGrid.Children.Add(titleText);
                headerGrid.Children.Add(saveBtn);
                headerBorder.Child = headerGrid;

                // Контент
                var scrollViewer = new ScrollViewer
                {
                    Margin = new Thickness(0, 60, 0, 0),
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto
                };

                var contentStack = new StackPanel
                {
                    Margin = new Thickness(16, 16, 16, 20)
                };

                // Поля формы
                TextBox nameTextBox = null;
                TextBox skuTextBox = null;
                TextBox priceTextBox = null;
                TextBox stockTextBox = null;
                ComboBox categoryComboBox = null;
                TextBox brandTextBox = null;
                TextBox sizeTextBox = null;
                TextBox colorTextBox = null;
                TextBox materialTextBox = null;
                TextBox descriptionTextBox = null;

                // Основная информация
                var mainCard = CreateIOSCard("📝 Основная информация");
                var mainStack = (StackPanel)((Border)mainCard.Child).Child;

                // Название
                var nameField = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                nameField.Children.Add(new TextBlock
                {
                    Text = "Название товара",
                    FontWeight = FontWeights.Medium,
                    Margin = new Thickness(0, 0, 0, 4)
                });
                nameTextBox = CreateIOSTextBox(product.Name);
                nameField.Children.Add(nameTextBox);
                mainStack.Children.Add(nameField);

                // Артикул
                var skuField = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                skuField.Children.Add(new TextBlock
                {
                    Text = "Артикул (SKU)",
                    FontWeight = FontWeights.Medium,
                    Margin = new Thickness(0, 0, 0, 4)
                });
                skuTextBox = CreateIOSTextBox(product.SKU);
                skuTextBox.IsReadOnly = true;
                skuField.Children.Add(skuTextBox);
                mainStack.Children.Add(skuField);

                // Цена
                var priceField = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                priceField.Children.Add(new TextBlock
                {
                    Text = "Цена (₽)",
                    FontWeight = FontWeights.Medium,
                    Margin = new Thickness(0, 0, 0, 4)
                });
                priceTextBox = CreateIOSTextBox(product.Price.ToString());
                priceTextBox.InputScope = new InputScope { Names = { new InputScopeName { NameValue = InputScopeNameValue.Number } } };
                priceField.Children.Add(priceTextBox);
                mainStack.Children.Add(priceField);

                // Количество
                var stockField = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                stockField.Children.Add(new TextBlock
                {
                    Text = "Количество на складе",
                    FontWeight = FontWeights.Medium,
                    Margin = new Thickness(0, 0, 0, 4)
                });
                stockTextBox = CreateIOSTextBox(product.Stock.ToString());
                stockTextBox.InputScope = new InputScope { Names = { new InputScopeName { NameValue = InputScopeNameValue.Number } } };
                stockField.Children.Add(stockTextBox);
                mainStack.Children.Add(stockField);

                contentStack.Children.Add(mainCard);

                // Категория
                var categoryCard = CreateIOSCard("🏷️ Категория");
                var categoryStack = (StackPanel)((Border)categoryCard.Child).Child;
                var categoryField = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                categoryField.Children.Add(new TextBlock
                {
                    Text = "Категория",
                    FontWeight = FontWeights.Medium,
                    Margin = new Thickness(0, 0, 0, 4)
                });
                categoryComboBox = CreateIOSComboBox();

                // Загружаем категории
                var categories = _productService.GetAllCategories();
                categoryComboBox.Items.Clear();
                foreach (var category in categories)
                {
                    categoryComboBox.Items.Add(category);
                }

                // Выбираем текущую категорию
                if (!string.IsNullOrEmpty(product.Category))
                {
                    categoryComboBox.SelectedItem = product.Category;
                }
                else if (categoryComboBox.Items.Count > 0)
                {
                    categoryComboBox.SelectedIndex = 0;
                }

                categoryField.Children.Add(categoryComboBox);
                categoryStack.Children.Add(categoryField);
                contentStack.Children.Add(categoryCard);

                // Детали товара
                var detailsCard = CreateIOSCard("📋 Детали товара");
                var detailsStack = (StackPanel)((Border)detailsCard.Child).Child;

                // Бренд
                var brandField = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                brandField.Children.Add(new TextBlock
                {
                    Text = "Бренд",
                    FontWeight = FontWeights.Medium,
                    Margin = new Thickness(0, 0, 0, 4)
                });
                brandTextBox = CreateIOSTextBox(product.Brand ?? "");
                brandField.Children.Add(brandTextBox);
                detailsStack.Children.Add(brandField);

                // Размер
                var sizeField = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                sizeField.Children.Add(new TextBlock
                {
                    Text = "Размер",
                    FontWeight = FontWeights.Medium,
                    Margin = new Thickness(0, 0, 0, 4)
                });
                sizeTextBox = CreateIOSTextBox(product.Size ?? "");
                sizeField.Children.Add(sizeTextBox);
                detailsStack.Children.Add(sizeField);

                // Цвет
                var colorField = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                colorField.Children.Add(new TextBlock
                {
                    Text = "Цвет",
                    FontWeight = FontWeights.Medium,
                    Margin = new Thickness(0, 0, 0, 4)
                });
                colorTextBox = CreateIOSTextBox(product.Color ?? "");
                colorField.Children.Add(colorTextBox);
                detailsStack.Children.Add(colorField);

                // Материал
                var materialField = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                materialField.Children.Add(new TextBlock
                {
                    Text = "Материал",
                    FontWeight = FontWeights.Medium,
                    Margin = new Thickness(0, 0, 0, 4)
                });
                materialTextBox = CreateIOSTextBox(product.Material ?? "");
                materialField.Children.Add(materialTextBox);
                detailsStack.Children.Add(materialField);

                contentStack.Children.Add(detailsCard);

                // Описание
                var descCard = CreateIOSCard("📄 Описание");
                var descStack = (StackPanel)((Border)descCard.Child).Child;
                var descField = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                descField.Children.Add(new TextBlock
                {
                    Text = "Описание товара",
                    FontWeight = FontWeights.Medium,
                    Margin = new Thickness(0, 0, 0, 4)
                });
                descriptionTextBox = CreateIOSTextBox(product.Description ?? "");
                descriptionTextBox.Height = 100;
                descriptionTextBox.TextWrapping = TextWrapping.Wrap;
                descriptionTextBox.AcceptsReturn = true;
                descField.Children.Add(descriptionTextBox);
                descStack.Children.Add(descField);
                contentStack.Children.Add(descCard);

                scrollViewer.Content = contentStack;

                // Обработчик сохранения
                saveBtn.Click += (s, e2) =>
                {
                    try
                    {
                        // Валидация
                        if (string.IsNullOrWhiteSpace(nameTextBox.Text))
                        {
                            MessageBox.Show("Введите название товара", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }

                        if (!decimal.TryParse(priceTextBox.Text, out decimal price) || price <= 0)
                        {
                            MessageBox.Show("Введите корректную цену", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }

                        if (!int.TryParse(stockTextBox.Text, out int stock) || stock < 0)
                        {
                            MessageBox.Show("Введите корректное количество", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }

                        // Обновляем данные товара
                        product.Name = nameTextBox.Text.Trim();
                        product.Price = price;
                        product.Stock = stock;
                        product.Category = categoryComboBox.SelectedItem?.ToString() ?? "Без категории";
                        product.Brand = brandTextBox.Text.Trim();
                        product.Size = sizeTextBox.Text.Trim();
                        product.Color = colorTextBox.Text.Trim();
                        product.Material = materialTextBox.Text.Trim();
                        product.Description = descriptionTextBox.Text.Trim();
                        product.IsAvailable = stock > 0;
                        product.UpdatedDate = DateTime.Now;
                        product.UpdateStockStatus();

                        // Сохраняем изменения через сервис
                        bool success = _productService.UpdateProduct(product);

                        if (success)
                        {
                            // Обновляем DataGrid
                            var index = _products.IndexOf(product);
                            if (index >= 0)
                            {
                                _products.RemoveAt(index);
                                _products.Insert(index, product);
                            }

                            ProductsDataGrid.ItemsSource = null;
                            ProductsDataGrid.ItemsSource = _products;

                            MessageBox.Show("Товар успешно обновлен!", "Успех",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                            dialog.Close();
                        }
                        else
                        {
                            MessageBox.Show("Не удалось обновить товар", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка при обновлении товара: {ex.Message}", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                };

                // Стиль для кнопки сохранения
                var saveBtnTemplate = new ControlTemplate(typeof(Button));
                var saveBtnBorder = new FrameworkElementFactory(typeof(Border));
                saveBtnBorder.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
                saveBtnBorder.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
                saveBtnBorder.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));

                var saveBtnContent = new FrameworkElementFactory(typeof(ContentPresenter));
                saveBtnContent.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
                saveBtnContent.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);

                saveBtnBorder.AppendChild(saveBtnContent);
                saveBtnTemplate.VisualTree = saveBtnBorder;

                var saveBtnTrigger = new Trigger { Property = Button.IsMouseOverProperty, Value = true };
                saveBtnTrigger.Setters.Add(new Setter(Border.OpacityProperty, 0.8) { TargetName = "border" });

                saveBtnTemplate.Triggers.Add(saveBtnTrigger);
                saveBtn.Template = saveBtnTemplate;

                mainGrid.Children.Add(headerBorder);
                mainGrid.Children.Add(scrollViewer);

                mainBorder.Child = mainGrid;
                dialog.Content = mainBorder;

                // Обработчик перетаскивания окна
                dialog.MouseLeftButtonDown += (s, e2) =>
                {
                    try
                    {
                        dialog.DragMove();
                    }
                    catch { }
                };

                dialog.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при открытии диалога: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ========== РАЗДЕЛ ЗАКАЗОВ ==========
        private void LoadOrders(string filter)
        {
            try
            {
                if (_orders == null)
                    _orders = new ObservableCollection<OrderInfo>();

                _orders.Clear();

                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT 
                            o.Id,
                            o.OrderNumber,
                            o.OrderDate,
                            o.CustomerName,
                            o.TotalAmount,
                            o.PaymentMethod,
                            o.Status,
                            u.FullName as SellerName,
                            o.UserId
                        FROM Orders o
                        LEFT JOIN Users u ON o.SellerId = u.Id
                        WHERE 1=1";

                    // Добавляем фильтры
                    if (filter == "today")
                        query += " AND CONVERT(DATE, o.OrderDate) = CONVERT(DATE, GETDATE())";
                    else if (filter == "week")
                        query += " AND o.OrderDate >= DATEADD(DAY, -7, GETDATE())";
                    else if (filter == "month")
                        query += " AND o.OrderDate >= DATEADD(MONTH, -1, GETDATE())";
                    else if (filter == "pending")
                        query += " AND o.Status IN ('Pending', 'Processing')";

                    query += " ORDER BY o.OrderDate DESC";

                    using (var command = new SqlCommand(query, connection))
                    {
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                _orders.Add(new OrderInfo
                                {
                                    Id = reader.GetInt32(0),
                                    OrderNumber = reader.GetString(1),
                                    OrderDate = reader.GetDateTime(2),
                                    CustomerName = reader["CustomerName"] != DBNull.Value ? reader.GetString(3) : "Не указано",
                                    TotalAmount = reader.GetDecimal(4),
                                    PaymentMethod = reader.GetString(5),
                                    Status = reader.GetString(6),
                                    SellerName = reader["SellerName"] != DBNull.Value ? reader.GetString(7) : "Неизвестно",
                                    UserId = reader["UserId"] != DBNull.Value ? reader.GetInt32(8) : 0
                                });
                            }
                        }
                    }
                }

                if (OrdersDataGrid != null)
                {
                    OrdersDataGrid.ItemsSource = null;
                    OrdersDataGrid.ItemsSource = _orders;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки заказов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void FilterOrders_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is Button button && button.Tag is string filter)
                {
                    ResetOrdersFilterButtons();
                    button.Background = new SolidColorBrush(Color.FromArgb(255, 128, 0, 32));
                    button.Foreground = Brushes.White;

                    LoadOrders(filter);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при фильтрации заказов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ResetOrdersFilterButtons()
        {
            try
            {
                var buttons = new[] {
                    FilterAllOrdersBtn, FilterTodayOrdersBtn, FilterWeekOrdersBtn,
                    FilterMonthOrdersBtn, FilterPendingOrdersBtn
                };

                var defaultColor = Color.FromArgb(255, 242, 242, 247);
                var textColor = Color.FromArgb(255, 128, 0, 32);

                foreach (var button in buttons)
                {
                    if (button != null)
                    {
                        button.Background = new SolidColorBrush(defaultColor);
                        button.Foreground = new SolidColorBrush(textColor);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка сброса кнопок фильтров: {ex.Message}");
            }
        }

        private void ViewOrderDetailsBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag != null)
            {
                int orderId = int.Parse(button.Tag.ToString());
                var order = _orders.FirstOrDefault(o => o.Id == orderId);

                if (order != null)
                {
                    ShowOrderDetails(order);
                }
            }
        }

        private void ShowOrderDetails(OrderInfo order)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT 
                            p.Name,
                            od.Quantity,
                            od.UnitPrice,
                            od.TotalPrice,
                            od.Size,
                            od.Color
                        FROM OrderDetails od
                        INNER JOIN Products p ON od.ProductId = p.Id
                        WHERE od.OrderId = @OrderId";

                    var dialog = new Window
                    {
                        Title = $"Детали заказа {order.OrderNumber}",
                        Width = 600,
                        Height = 500,
                        WindowStartupLocation = WindowStartupLocation.CenterOwner,
                        Owner = this,
                        Background = new SolidColorBrush(Color.FromArgb(255, 242, 242, 247))
                    };

                    var grid = new Grid();
                    grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                    grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                    grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

                    // Информация о заказе
                    var orderInfoBorder = new Border
                    {
                        Background = Brushes.White,
                        CornerRadius = new CornerRadius(10),
                        Margin = new Thickness(20, 20, 20, 10),
                        Padding = new Thickness(15)
                    };

                    var orderInfoPanel = new StackPanel();

                    orderInfoPanel.Children.Add(new TextBlock
                    {
                        Text = $"Заказ №{order.OrderNumber}",
                        FontSize = 18,
                        FontWeight = FontWeights.Bold,
                        Margin = new Thickness(0, 0, 0, 10)
                    });

                    orderInfoPanel.Children.Add(new TextBlock
                    {
                        Text = $"Дата: {order.OrderDate:dd.MM.yyyy HH:mm}",
                        FontSize = 14,
                        Margin = new Thickness(0, 0, 0, 5)
                    });

                    orderInfoPanel.Children.Add(new TextBlock
                    {
                        Text = $"Клиент: {order.CustomerName}",
                        FontSize = 14,
                        Margin = new Thickness(0, 0, 0, 5)
                    });

                    orderInfoPanel.Children.Add(new TextBlock
                    {
                        Text = $"Статус: {order.Status}",
                        FontSize = 14,
                        Margin = new Thickness(0, 0, 0, 5)
                    });

                    orderInfoPanel.Children.Add(new TextBlock
                    {
                        Text = $"Способ оплаты: {order.PaymentMethod}",
                        FontSize = 14,
                        Margin = new Thickness(0, 0, 0, 5)
                    });

                    orderInfoPanel.Children.Add(new TextBlock
                    {
                        Text = $"Общая сумма: {order.TotalAmount:N0} ₽",
                        FontSize = 16,
                        FontWeight = FontWeights.Bold,
                        Margin = new Thickness(0, 10, 0, 0)
                    });

                    orderInfoBorder.Child = orderInfoPanel;
                    Grid.SetRow(orderInfoBorder, 0);

                    // Таблица товаров
                    var dataGrid = new DataGrid
                    {
                        AutoGenerateColumns = false,
                        IsReadOnly = true,
                        Margin = new Thickness(20, 0, 20, 10),
                        Background = Brushes.White
                    };

                    dataGrid.Columns.Add(new DataGridTextColumn
                    {
                        Header = "Товар",
                        Binding = new Binding("Name"),
                        Width = 200
                    });

                    dataGrid.Columns.Add(new DataGridTextColumn
                    {
                        Header = "Кол-во",
                        Binding = new Binding("Quantity"),
                        Width = 80
                    });

                    dataGrid.Columns.Add(new DataGridTextColumn
                    {
                        Header = "Цена",
                        Binding = new Binding("UnitPrice"),
                        Width = 100
                    });

                    dataGrid.Columns.Add(new DataGridTextColumn
                    {
                        Header = "Сумма",
                        Binding = new Binding("TotalPrice"),
                        Width = 100
                    });

                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@OrderId", order.Id);
                        using (var reader = command.ExecuteReader())
                        {
                            var items = new System.Collections.Generic.List<object>();
                            while (reader.Read())
                            {
                                items.Add(new
                                {
                                    Name = reader.GetString(0),
                                    Quantity = reader.GetInt32(1),
                                    UnitPrice = reader.GetDecimal(2),
                                    TotalPrice = reader.GetDecimal(3)
                                });
                            }
                            dataGrid.ItemsSource = items;
                        }
                    }

                    var scrollViewer = new ScrollViewer
                    {
                        Content = dataGrid,
                        VerticalScrollBarVisibility = ScrollBarVisibility.Auto
                    };

                    Grid.SetRow(scrollViewer, 1);

                    // Кнопки управления
                    var buttonPanel = new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 0, 0, 20)
                    };

                    var closeButton = new Button
                    {
                        Content = "Закрыть",
                        Width = 150,
                        Height = 40,
                        Margin = new Thickness(5),
                        Background = new SolidColorBrush(Color.FromArgb(255, 128, 0, 32)),
                        Foreground = Brushes.White,
                        BorderThickness = new Thickness(0),
                        Cursor = Cursors.Hand
                    };
                    closeButton.Click += (s, e) => dialog.Close();

                    buttonPanel.Children.Add(closeButton);

                    Grid.SetRow(buttonPanel, 2);

                    grid.Children.Add(orderInfoBorder);
                    grid.Children.Add(scrollViewer);
                    grid.Children.Add(buttonPanel);

                    dialog.Content = grid;
                    dialog.ShowDialog();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки деталей заказа: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ========== РАЗДЕЛ КАТЕГОРИЙ ==========
        private void LoadCategories()
        {
            try
            {
                if (_categories == null)
                    _categories = new ObservableCollection<CategoryInfo>();

                _categories.Clear();

                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT 
                            c.Id,
                            c.Name,
                            c.Description,
                            (SELECT COUNT(*) FROM Products WHERE CategoryId = c.Id) as ProductCount
                        FROM Categories c
                        WHERE c.IsActive = 1
                        ORDER BY c.Name";

                    using (var command = new SqlCommand(query, connection))
                    {
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                _categories.Add(new CategoryInfo
                                {
                                    Id = reader.GetInt32(0),
                                    Name = reader.GetString(1),
                                    Description = reader["Description"] != DBNull.Value ? reader.GetString(2) : "",
                                    ProductCount = reader.GetInt32(3)
                                });
                            }
                        }
                    }
                }

                if (CategoriesDataGrid != null)
                {
                    CategoriesDataGrid.ItemsSource = null;
                    CategoriesDataGrid.ItemsSource = _categories;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки категорий: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void EditCategoryBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag != null)
            {
                int categoryId = int.Parse(button.Tag.ToString());
                var category = _categories.FirstOrDefault(c => c.Id == categoryId);

                if (category != null)
                {
                    ShowEditCategoryIOSDialog(category);
                }
            }
        }

        private void DeleteCategoryBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag != null)
            {
                int categoryId = int.Parse(button.Tag.ToString());
                var category = _categories.FirstOrDefault(c => c.Id == categoryId);

                if (category != null)
                {
                    var result = MessageBox.Show($"Вы уверены, что хотите удалить категорию {category.Name}?\nВсе товары в этой категории будут перемещены в 'Без категории'.",
                        "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);

                    if (result == MessageBoxResult.Yes)
                    {
                        try
                        {
                            using (var connection = new SqlConnection(_connectionString))
                            {
                                connection.Open();

                                // Обновляем товары этой категории на NULL
                                string updateQuery = "UPDATE Products SET CategoryId = NULL WHERE CategoryId = @CategoryId";
                                using (var updateCommand = new SqlCommand(updateQuery, connection))
                                {
                                    updateCommand.Parameters.AddWithValue("@CategoryId", categoryId);
                                    updateCommand.ExecuteNonQuery();
                                }

                                // Помечаем категорию как неактивную
                                string deleteQuery = "UPDATE Categories SET IsActive = 0 WHERE Id = @CategoryId";
                                using (var deleteCommand = new SqlCommand(deleteQuery, connection))
                                {
                                    deleteCommand.Parameters.AddWithValue("@CategoryId", categoryId);
                                    deleteCommand.ExecuteNonQuery();
                                }

                                _categories.Remove(category);
                                MessageBox.Show("Категория успешно удалена", "Успех",
                                    MessageBoxButton.OK, MessageBoxImage.Information);
                                LoadCategories();
                            }
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Ошибка удаления категории: {ex.Message}", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
            }
        }

        private void AddCategoryBtn_Click(object sender, RoutedEventArgs e)
        {
            ShowAddCategoryIOSDialog();
        }

        // ========== ДОБАВЛЕНИЕ КАТЕГОРИИ (IOS СТИЛЬ) ==========
        private void ShowAddCategoryIOSDialog()
        {
            try
            {
                var dialog = new Window
                {
                    Title = "Добавление категории",
                    Width = 450,
                    Height = 350,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    Owner = this,
                    Background = Brushes.White,
                    WindowStyle = WindowStyle.None,
                    AllowsTransparency = true
                };

                // Главный контейнер
                var mainBorder = new Border
                {
                    CornerRadius = new CornerRadius(14),
                    Background = new SolidColorBrush(Color.FromArgb(255, 255, 255, 255)),
                    Margin = new Thickness(20),
                    Effect = new System.Windows.Media.Effects.DropShadowEffect
                    {
                        ShadowDepth = 0,
                        BlurRadius = 20,
                        Opacity = 0.1,
                        Color = Colors.Black
                    }
                };

                var mainGrid = new Grid();

                // Заголовок окна
                var headerBorder = new Border
                {
                    Height = 60,
                    Background = new SolidColorBrush(Color.FromArgb(255, 242, 242, 247)),
                    VerticalAlignment = VerticalAlignment.Top,
                    BorderBrush = new SolidColorBrush(Color.FromArgb(255, 229, 229, 234)),
                    BorderThickness = new Thickness(0, 0, 0, 1)
                };

                var headerGrid = new Grid();
                headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                // Кнопка закрытия
                var closeBtn = new Button
                {
                    Content = "✕",
                    Width = 30,
                    Height = 30,
                    Background = Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    FontSize = 16,
                    Foreground = new SolidColorBrush(Color.FromArgb(255, 142, 142, 147)),
                    Margin = new Thickness(16, 0, 0, 0)
                };
                closeBtn.Click += (s, e2) => dialog.Close();
                Grid.SetColumn(closeBtn, 0);

                // Заголовок
                var titleText = new TextBlock
                {
                    Text = "🏷️ Добавить категорию",
                    FontSize = 20,
                    FontWeight = FontWeights.SemiBold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(titleText, 1);

                // Кнопка сохранения
                var saveBtn = new Button
                {
                    Content = "Готово",
                    Width = 100,
                    Height = 44,
                    Background = new SolidColorBrush(Color.FromArgb(255, 128, 0, 32)),
                    Foreground = Brushes.White,
                    BorderThickness = new Thickness(0),
                    FontSize = 16,
                    FontWeight = FontWeights.Medium,
                    Margin = new Thickness(0, 0, 16, 0),
                    Cursor = Cursors.Hand
                };
                Grid.SetColumn(saveBtn, 2);

                headerGrid.Children.Add(closeBtn);
                headerGrid.Children.Add(titleText);
                headerGrid.Children.Add(saveBtn);
                headerBorder.Child = headerGrid;

                // Контент
                var contentStack = new StackPanel
                {
                    Margin = new Thickness(20, 70, 20, 20)
                };

                // Поля формы
                var nameTextBox = new TextBox
                {
                    Background = new SolidColorBrush(Color.FromArgb(255, 242, 242, 247)),
                    Foreground = new SolidColorBrush(Colors.Black),
                    BorderThickness = new Thickness(0),
                    FontSize = 16,
                    Padding = new Thickness(12),
                    Height = 44
                };
                var descTextBox = new TextBox
                {
                    Background = new SolidColorBrush(Color.FromArgb(255, 242, 242, 247)),
                    Foreground = new SolidColorBrush(Colors.Black),
                    BorderThickness = new Thickness(0),
                    FontSize = 16,
                    Padding = new Thickness(12),
                    Height = 60,
                    TextWrapping = TextWrapping.Wrap,
                    AcceptsReturn = true
                };

                // Основная информация
                var mainnCard = CreateIOSCard("📝 Информация о категории");
                var mainnBorder = mainnCard.Child as StackPanel;
                if (mainnBorder != null)
                {
                    var mainnStack = new StackPanel();
                    // Название
                    var nameField = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                    nameField.Children.Add(new TextBlock
                    {
                        Text = "Название категории",
                        FontWeight = FontWeights.Medium,
                        Margin = new Thickness(0, 0, 0, 4)
                    });
                    nameField.Children.Add(nameTextBox);
                    mainnBorder.Children.Add(nameField);

                    // Описание
                    var descField = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                    descField.Children.Add(new TextBlock
                    {
                        Text = "Описание",
                        FontWeight = FontWeights.Medium,
                        Margin = new Thickness(0, 0, 0, 4)
                    });
                    descField.Children.Add(descTextBox);
                    mainnBorder.Children.Add(descField);

                }
                contentStack.Children.Add(mainnCard);

                // Обработчик сохранения
                saveBtn.Click += (s, e2) =>
                {
                    try
                    {
                        string name = nameTextBox.Text.Trim();
                        string description = descTextBox.Text.Trim();

                        if (string.IsNullOrWhiteSpace(name))
                        {
                            MessageBox.Show("Введите название категории", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }

                        // Используем прямой SQL запрос для добавления категории
                        using (var connection = new SqlConnection(_connectionString))
                        {
                            connection.Open();
                            string query = @"
                        IF NOT EXISTS (SELECT 1 FROM Categories WHERE Name = @Name)
                        BEGIN
                            INSERT INTO Categories (Name, Description, IsActive, SortOrder, CreatedDate) 
                            VALUES (@Name, @Description, 1, 99, GETDATE());
                            SELECT SCOPE_IDENTITY();
                        END
                        ELSE
                        BEGIN
                            SELECT -1;
                        END";

                            using (var command = new SqlCommand(query, connection))
                            {
                                command.Parameters.AddWithValue("@Name", name);
                                command.Parameters.AddWithValue("@Description",
                                    string.IsNullOrWhiteSpace(description) ? DBNull.Value : (object)description);

                                var result = command.ExecuteScalar();

                                if (result != null && result != DBNull.Value)
                                {
                                    int categoryId = Convert.ToInt32(result);

                                    if (categoryId > 0)
                                    {
                                        // Добавляем категорию в коллекцию
                                        _categories.Add(new CategoryInfo
                                        {
                                            Id = categoryId,
                                            Name = name,
                                            Description = description,
                                            ProductCount = 0
                                        });

                                        // Обновляем DataGrid
                                        CategoriesDataGrid.ItemsSource = null;
                                        CategoriesDataGrid.ItemsSource = _categories;

                                        MessageBox.Show("Категория успешно добавлена", "Успех",
                                            MessageBoxButton.OK, MessageBoxImage.Information);
                                        dialog.Close();
                                    }
                                    else
                                    {
                                        MessageBox.Show("Категория с таким названием уже существует", "Ошибка",
                                            MessageBoxButton.OK, MessageBoxImage.Warning);
                                    }
                                }
                                else
                                {
                                    MessageBox.Show("Не удалось добавить категорию", "Ошибка",
                                        MessageBoxButton.OK, MessageBoxImage.Error);
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка добавления категории: {ex.Message}", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                };

                // Стиль для кнопки сохранения
                var saveBtnTemplate = new ControlTemplate(typeof(Button));
                var saveBtnBorder = new FrameworkElementFactory(typeof(Border));
                saveBtnBorder.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
                saveBtnBorder.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
                saveBtnBorder.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));

                var saveBtnContent = new FrameworkElementFactory(typeof(ContentPresenter));
                saveBtnContent.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
                saveBtnContent.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);

                saveBtnBorder.AppendChild(saveBtnContent);
                saveBtnTemplate.VisualTree = saveBtnBorder;

                var saveBtnTrigger = new Trigger { Property = Button.IsMouseOverProperty, Value = true };

                saveBtnTemplate.Triggers.Add(saveBtnTrigger);
                saveBtn.Template = saveBtnTemplate;

                mainGrid.Children.Add(headerBorder);
                mainGrid.Children.Add(contentStack);

                mainBorder.Child = mainGrid;
                dialog.Content = mainBorder;

                // Обработчик перетаскивания окна
                dialog.MouseLeftButtonDown += (s, e2) =>
                {
                    try
                    {
                        dialog.DragMove();
                    }
                    catch { }
                };

                dialog.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при открытии диалога: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ========== РЕДАКТИРОВАНИЕ КАТЕГОРИИ (IOS СТИЛЬ) ==========
        private void ShowEditCategoryIOSDialog(CategoryInfo category)
        {
            try
            {
                var dialog = new Window
                {
                    Title = "Редактирование категории",
                    Width = 500,
                    Height = 350,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    Owner = this,
                    Background = Brushes.White,
                    WindowStyle = WindowStyle.None,
                    AllowsTransparency = true
                };

                // Главный контейнер
                var mainBorder = new Border
                {
                    CornerRadius = new CornerRadius(14),
                    Background = new SolidColorBrush(Color.FromArgb(255, 255, 255, 255)),
                    Margin = new Thickness(20),
                    Effect = new System.Windows.Media.Effects.DropShadowEffect
                    {
                        ShadowDepth = 0,
                        BlurRadius = 20,
                        Opacity = 0.1,
                        Color = Colors.Black
                    }
                };

                var mainGrid = new Grid();

                // Заголовок окна
                var headerBorder = new Border
                {
                    Height = 60,
                    Background = new SolidColorBrush(Color.FromArgb(255, 242, 242, 247)),
                    VerticalAlignment = VerticalAlignment.Top,
                    BorderBrush = new SolidColorBrush(Color.FromArgb(255, 229, 229, 234)),
                    BorderThickness = new Thickness(0, 0, 0, 1)
                };

                var headerGrid = new Grid();
                headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                // Кнопка закрытия
                var closeBtn = new Button
                {
                    Content = "✕",
                    Width = 30,
                    Height = 30,
                    Background = Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    FontSize = 16,
                    Foreground = new SolidColorBrush(Color.FromArgb(255, 142, 142, 147)),
                    Margin = new Thickness(16, 0, 0, 0)
                };
                closeBtn.Click += (s, e2) => dialog.Close();
                Grid.SetColumn(closeBtn, 0);

                // Заголовок
                var titleText = new TextBlock
                {
                    Text = "✏️ Редактировать категорию",
                    FontSize = 20,
                    FontWeight = FontWeights.SemiBold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(titleText, 1);

                // Кнопка сохранения
                var saveBtn = new Button
                {
                    Content = "Сохранить",
                    Width = 100,
                    Height = 44,
                    Background = new SolidColorBrush(Color.FromArgb(255, 128, 0, 32)),
                    Foreground = Brushes.White,
                    BorderThickness = new Thickness(0),
                    FontSize = 16,
                    FontWeight = FontWeights.Medium,
                    Margin = new Thickness(0, 0, 16, 0),
                    Cursor = Cursors.Hand
                };
                Grid.SetColumn(saveBtn, 2);

                headerGrid.Children.Add(closeBtn);
                headerGrid.Children.Add(titleText);
                headerGrid.Children.Add(saveBtn);
                headerBorder.Child = headerGrid;

                // Контент
                var contentStack = new StackPanel
                {
                    Margin = new Thickness(20, 60, 20, 20)
                };

                // Поля формы
                var nameTextBox = new TextBox
                {
                    Text = category.Name,
                    Background = new SolidColorBrush(Color.FromArgb(255, 242, 242, 247)),
                    Foreground = new SolidColorBrush(Colors.Black),
                    BorderThickness = new Thickness(0),
                    FontSize = 16,
                    Padding = new Thickness(12),
                    Height = 44
                };
                var descTextBox = new TextBox
                {
                    Text = category.Description,
                    Background = new SolidColorBrush(Color.FromArgb(255, 242, 242, 247)),
                    Foreground = new SolidColorBrush(Colors.Black),
                    BorderThickness = new Thickness(0),
                    FontSize = 16,
                    Padding = new Thickness(12),
                    Height = 60,
                    TextWrapping = TextWrapping.Wrap,
                    AcceptsReturn = true
                };

                // Основная информация
                var mainnCard = CreateIOSCard("📝 Информация о категории");
                var mainnBorder = mainnCard.Child as StackPanel;
                if (mainnBorder != null)
                {
                    var mainnStack = new StackPanel();
                    // Название
                    var nameField = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                    nameField.Children.Add(new TextBlock
                    {
                        Text = "Название категории",
                        FontWeight = FontWeights.Medium,
                        Margin = new Thickness(0, 0, 0, 4)
                    });
                    nameField.Children.Add(nameTextBox);
                    mainnBorder.Children.Add(nameField);

                    // Описание
                    var descField = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
                    descField.Children.Add(new TextBlock
                    {
                        Text = "Описание",
                        FontWeight = FontWeights.Medium,
                        Margin = new Thickness(0, 0, 0, 4)
                    });
                    descField.Children.Add(descTextBox);
                    mainnBorder.Children.Add(descField);

                }
                contentStack.Children.Add(mainnCard);

                // Обработчик сохранения
                saveBtn.Click += (s, e2) =>
                {
                    try
                    {
                        string newName = nameTextBox.Text.Trim();
                        string newDesc = descTextBox.Text.Trim();

                        if (string.IsNullOrWhiteSpace(newName))
                        {
                            MessageBox.Show("Введите название категории", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }

                        // Используем прямой SQL запрос для обновления категории
                        using (var connection = new SqlConnection(_connectionString))
                        {
                            connection.Open();
                            string query = @"
                        UPDATE Categories 
                        SET Name = @Name, 
                            Description = @Description 
                        WHERE Id = @Id";

                            using (var command = new SqlCommand(query, connection))
                            {
                                command.Parameters.AddWithValue("@Id", category.Id);
                                command.Parameters.AddWithValue("@Name", newName);
                                command.Parameters.AddWithValue("@Description",
                                    string.IsNullOrWhiteSpace(newDesc) ? DBNull.Value : (object)newDesc);

                                int rowsAffected = command.ExecuteNonQuery();

                                if (rowsAffected > 0)
                                {
                                    // Обновляем данные в коллекции
                                    category.Name = newName;
                                    category.Description = newDesc;

                                    // Обновляем DataGrid
                                    CategoriesDataGrid.ItemsSource = null;
                                    CategoriesDataGrid.ItemsSource = _categories;

                                    MessageBox.Show("Категория успешно обновлена", "Успех",
                                        MessageBoxButton.OK, MessageBoxImage.Information);
                                    dialog.Close();
                                }
                                else
                                {
                                    MessageBox.Show("Не удалось обновить категорию", "Ошибка",
                                        MessageBoxButton.OK, MessageBoxImage.Error);
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка обновления категории: {ex.Message}", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                };

                // Стиль для кнопки сохранения
                var saveBtnTemplate = new ControlTemplate(typeof(Button));
                var saveBtnBorder = new FrameworkElementFactory(typeof(Border));
                saveBtnBorder.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
                saveBtnBorder.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
                saveBtnBorder.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));

                var saveBtnContent = new FrameworkElementFactory(typeof(ContentPresenter));
                saveBtnContent.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
                saveBtnContent.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);

                saveBtnBorder.AppendChild(saveBtnContent);
                saveBtnTemplate.VisualTree = saveBtnBorder;

                var saveBtnTrigger = new Trigger { Property = Button.IsMouseOverProperty, Value = true };

                saveBtnTemplate.Triggers.Add(saveBtnTrigger);
                saveBtn.Template = saveBtnTemplate;

                mainGrid.Children.Add(headerBorder);
                mainGrid.Children.Add(contentStack);

                mainBorder.Child = mainGrid;
                dialog.Content = mainBorder;

                // Обработчик перетаскивания окна
                dialog.MouseLeftButtonDown += (s, e2) =>
                {
                    try
                    {
                        dialog.DragMove();
                    }
                    catch { }
                };

                dialog.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при открытии диалога: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ========== РАЗДЕЛ ОТЧЕТОВ ==========
        private void LoadReportStatistics()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    // Общая выручка
                    string revenueQuery = "SELECT ISNULL(SUM(TotalAmount), 0) FROM Orders WHERE Status = 'Delivered'";
                    using (var command = new SqlCommand(revenueQuery, connection))
                    {
                        decimal totalRevenue = (decimal)command.ExecuteScalar();
                        if (TotalRevenueText != null)
                            TotalRevenueText.Text = $"{totalRevenue:N0} ₽";
                    }

                    // Количество заказов
                    string ordersQuery = "SELECT COUNT(*) FROM Orders WHERE Status = 'Delivered'";
                    using (var command = new SqlCommand(ordersQuery, connection))
                    {
                        int totalOrders = (int)command.ExecuteScalar();
                        if (TotalOrdersText != null)
                            TotalOrdersText.Text = totalOrders.ToString();
                    }

                    // Средний чек
                    string avgQuery = "SELECT ISNULL(AVG(TotalAmount), 0) FROM Orders WHERE Status = 'Delivered'";
                    using (var command = new SqlCommand(avgQuery, connection))
                    {
                        decimal avgOrder = (decimal)command.ExecuteScalar();
                        if (AverageOrderText != null)
                            AverageOrderText.Text = $"{avgOrder:N0} ₽";
                    }

                    // Товаров на складе
                    string productsQuery = "SELECT SUM(Stock) FROM Products WHERE IsAvailable = 1";
                    using (var command = new SqlCommand(productsQuery, connection))
                    {
                        object result = command.ExecuteScalar();
                        if (result != DBNull.Value && result != null)
                        {
                            int totalProducts = Convert.ToInt32(result);
                            if (TotalProductsText != null)
                                TotalProductsText.Text = totalProducts.ToString();
                        }
                        else
                        {
                            if (TotalProductsText != null)
                                TotalProductsText.Text = "0";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки статистики: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadSalesDetails()
        {
            try
            {
                if (_salesDetails == null)
                    _salesDetails = new ObservableCollection<SalesDetail>();

                _salesDetails.Clear();

                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT 
                            p.Name as ProductName,
                            c.Name as CategoryName,
                            SUM(od.Quantity) as QuantitySold,
                            SUM(od.TotalPrice) as Revenue,
                            MAX(o.OrderDate) as LastSaleDate
                        FROM OrderDetails od
                        INNER JOIN Orders o ON od.OrderId = o.Id
                        INNER JOIN Products p ON od.ProductId = p.Id
                        LEFT JOIN Categories c ON p.CategoryId = c.Id
                        WHERE o.Status = 'Delivered'
                        GROUP BY p.Name, c.Name
                        ORDER BY Revenue DESC";

                    using (var command = new SqlCommand(query, connection))
                    {
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                _salesDetails.Add(new SalesDetail
                                {
                                    ProductName = reader.GetString(0),
                                    Category = reader["CategoryName"] != DBNull.Value ? reader.GetString(1) : "Без категории",
                                    QuantitySold = Convert.ToInt32(reader["QuantitySold"]),
                                    Revenue = reader.GetDecimal(3),
                                    SaleDate = reader.GetDateTime(4)
                                });
                            }
                        }
                    }
                }

                if (SalesDetailsGrid != null)
                {
                    SalesDetailsGrid.ItemsSource = null;
                    SalesDetailsGrid.ItemsSource = _salesDetails;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки деталей продаж: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadSalesByCategory()
        {
            try
            {
                if (_salesByCategory == null)
                    _salesByCategory = new ObservableCollection<SalesByCategory>();

                _salesByCategory.Clear();

                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT 
                            ISNULL(c.Name, 'Без категории') as CategoryName,
                            SUM(od.TotalPrice) as TotalSales,
                            SUM(od.Quantity) as QuantitySold
                        FROM OrderDetails od
                        INNER JOIN Orders o ON od.OrderId = o.Id
                        INNER JOIN Products p ON od.ProductId = p.Id
                        LEFT JOIN Categories c ON p.CategoryId = c.Id
                        WHERE o.Status = 'Delivered'
                        GROUP BY c.Name
                        ORDER BY TotalSales DESC";

                    using (var command = new SqlCommand(query, connection))
                    {
                        using (var reader = command.ExecuteReader())
                        {
                            decimal totalSales = 0;

                            // Сначала собираем все данные
                            var tempList = new List<SalesByCategory>();
                            while (reader.Read())
                            {
                                var sales = new SalesByCategory
                                {
                                    CategoryName = reader.GetString(0),
                                    TotalSales = reader.GetDecimal(1),
                                    QuantitySold = reader.GetInt32(2)
                                };
                                tempList.Add(sales);
                                totalSales += sales.TotalSales;
                            }

                            // Рассчитываем проценты
                            foreach (var sales in tempList)
                            {
                                sales.Percentage = totalSales > 0 ? (double)(sales.TotalSales / totalSales * 100) : 0;
                                _salesByCategory.Add(sales);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки продаж по категориям: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadTopProducts()
        {
            try
            {
                if (_topProducts == null)
                    _topProducts = new ObservableCollection<TopProduct>();

                _topProducts.Clear();

                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT TOP 5
                            p.Name,
                            SUM(od.Quantity) as QuantitySold,
                            SUM(od.TotalPrice) as Revenue,
                            ISNULL(c.Name, 'Без категории') as CategoryName
                        FROM OrderDetails od
                        INNER JOIN Orders o ON od.OrderId = o.Id
                        INNER JOIN Products p ON od.ProductId = p.Id
                        LEFT JOIN Categories c ON p.CategoryId = c.Id
                        WHERE o.Status = 'Delivered'
                        GROUP BY p.Name, c.Name
                        ORDER BY QuantitySold DESC";

                    using (var command = new SqlCommand(query, connection))
                    {
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                _topProducts.Add(new TopProduct
                                {
                                    Name = reader.GetString(0),
                                    QuantitySold = Convert.ToInt32(reader["QuantitySold"]),
                                    Revenue = reader.GetDecimal(2),
                                    Category = reader.GetString(3)
                                });
                            }
                        }
                    }
                }

                if (TopProductsList != null)
                {
                    TopProductsList.ItemsSource = null;
                    TopProductsList.ItemsSource = _topProducts;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки топ товаров: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DrawSalesChart()
        {
            try
            {
                // Очищаем canvas
                SalesChartCanvas.Children.Clear();

                // Скрываем placeholder
                if (ChartPlaceholder != null)
                    ChartPlaceholder.Visibility = Visibility.Collapsed;

                if (_salesByCategory == null || _salesByCategory.Count == 0)
                {
                    if (ChartPlaceholder != null)
                    {
                        ChartPlaceholder.Text = "Нет данных для отображения диаграммы";
                        ChartPlaceholder.Visibility = Visibility.Visible;
                    }
                    return;
                }

                double canvasWidth = SalesChartCanvas.ActualWidth;
                double canvasHeight = SalesChartCanvas.ActualHeight;
                double centerX = canvasWidth / 2;
                double centerY = canvasHeight / 2;
                double radius = Math.Min(centerX, centerY) * 0.8;

                // Рассчитываем начальные углы для сегментов круговой диаграммы
                double startAngle = 0;
                double totalPercentage = 0;

                // Рисуем сегменты диаграммы
                for (int i = 0; i < _salesByCategory.Count && i < _chartColors.Length; i++)
                {
                    var sales = _salesByCategory[i];
                    double sweepAngle = sales.Percentage * 3.6; // 1% = 3.6 градуса

                    // Создаем сегмент круговой диаграммы
                    var segment = new Path();
                    segment.Fill = new SolidColorBrush(_chartColors[i]);

                    // Рассчитываем точки для сегмента
                    var geometry = new PathGeometry();
                    var figure = new PathFigure();
                    figure.StartPoint = new Point(centerX, centerY);

                    // Добавляем дугу
                    var arcSegment = new ArcSegment();
                    double endAngle = startAngle + sweepAngle;
                    arcSegment.Point = GetPointOnCircle(centerX, centerY, radius, endAngle);
                    arcSegment.Size = new Size(radius, radius);
                    arcSegment.IsLargeArc = sweepAngle > 180;
                    arcSegment.SweepDirection = SweepDirection.Clockwise;

                    figure.Segments.Add(new LineSegment(GetPointOnCircle(centerX, centerY, radius, startAngle), true));
                    figure.Segments.Add(arcSegment);
                    figure.IsClosed = true;

                    geometry.Figures.Add(figure);
                    segment.Data = geometry;

                    SalesChartCanvas.Children.Add(segment);

                    // Добавляем легенду
                    double legendX = 20;
                    double legendY = 20 + (i * 25);

                    var legendRect = new Rectangle
                    {
                        Width = 15,
                        Height = 15,
                        Fill = new SolidColorBrush(_chartColors[i]),
                        RadiusX = 3,
                        RadiusY = 3,
                        Margin = new Thickness(legendX, legendY, 0, 0)
                    };

                    var legendText = new TextBlock
                    {
                        Text = $"{sales.CategoryName}: {sales.TotalSales:N0} ₽ ({sales.Percentage:F1}%)",
                        Foreground = Brushes.Black,
                        FontSize = 12,
                        Margin = new Thickness(legendX + 20, legendY, 0, 0),
                        VerticalAlignment = VerticalAlignment.Top
                    };

                    SalesChartCanvas.Children.Add(legendRect);
                    SalesChartCanvas.Children.Add(legendText);

                    // Обновляем углы для следующего сегмента
                    startAngle = endAngle;
                    totalPercentage += sales.Percentage;
                }

                // Добавляем заголовок в центре
                var centerText = new TextBlock
                {
                    Text = "Продажи\nпо категориям",
                    Foreground = Brushes.Black,
                    FontSize = 14,
                    FontWeight = FontWeights.Bold,
                    TextAlignment = TextAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };

                Canvas.SetLeft(centerText, centerX - 50);
                Canvas.SetTop(centerText, centerY - 20);
                SalesChartCanvas.Children.Add(centerText);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка отрисовки диаграммы: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private Point GetPointOnCircle(double centerX, double centerY, double radius, double angle)
        {
            // Конвертируем угол из градусов в радианы
            double angleRad = (angle - 90) * Math.PI / 180.0;
            double x = centerX + radius * Math.Cos(angleRad);
            double y = centerY + radius * Math.Sin(angleRad);
            return new Point(x, y);
        }

        private void GenerateReportBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string period = "all";
                if (ReportPeriodComboBox.SelectedItem is ComboBoxItem selectedItem)
                {
                    period = selectedItem.Tag?.ToString() ?? "all";
                }

                // Обновляем данные для выбранного периода
                LoadReportStatistics();
                LoadSalesDetails();
                LoadTopProducts();
                LoadSalesByCategory();
                DrawSalesChart();

                MessageBox.Show($"Отчет успешно обновлен за период: {GetPeriodName(period)}", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка генерации отчета: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string GetPeriodName(string period)
        {
            switch (period)
            {
                case "today": return "Сегодня";
                case "week": return "Неделя";
                case "month": return "Месяц";
                case "all": return "Все время";
                default: return "Все время";
            }
        }

        // ========== БЫСТРАЯ СТАТИСТИКА ==========
        private void ShowQuickStatistics()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    // Получаем статистику
                    string usersQuery = "SELECT COUNT(*) FROM Users";
                    string productsQuery = "SELECT COUNT(*) FROM Products";
                    string ordersQuery = "SELECT COUNT(*) FROM Orders";
                    string revenueQuery = "SELECT ISNULL(SUM(TotalAmount), 0) FROM Orders WHERE Status = 'Delivered'";

                    int userCount, productCount, orderCount;
                    decimal totalRevenue;

                    using (var command = new SqlCommand(usersQuery, connection))
                    {
                        userCount = (int)command.ExecuteScalar();
                    }

                    using (var command = new SqlCommand(productsQuery, connection))
                    {
                        productCount = (int)command.ExecuteScalar();
                    }

                    using (var command = new SqlCommand(ordersQuery, connection))
                    {
                        orderCount = (int)command.ExecuteScalar();
                    }

                    using (var command = new SqlCommand(revenueQuery, connection))
                    {
                        totalRevenue = (decimal)command.ExecuteScalar();
                    }

                    string stats = $"📊 БЫСТРАЯ СТАТИСТИКА\n\n" +
                                  $"👥 Пользователей: {userCount}\n" +
                                  $"🛍️ Товаров: {productCount}\n" +
                                  $"📦 Заказов: {orderCount}\n" +
                                  $"💰 Общая выручка: {totalRevenue:N0} ₽\n" +
                                  $"📅 Дата: {DateTime.Now:dd.MM.yyyy}";

                    MessageBox.Show(stats, "Быстрая статистика",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка получения статистики: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ========== УПРАВЛЕНИЕ ОКНОМ ==========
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
                this.Close();
            }
        }

        private void Window_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            try
            {
                var windowContextMenu = new ContextMenu();

                var refreshItem = new MenuItem { Header = "🔄 Обновить все данные" };
                refreshItem.Click += (s, e2) =>
                {
                    LoadUsers();
                    LoadProducts();
                    LoadOrders("all");
                    LoadCategories();
                    LoadReportStatistics();
                };

                var statsItem = new MenuItem { Header = "📊 Системная статистика" };
                statsItem.Click += (s, e2) =>
                {
                    ShowSystemStatistics();
                };

                windowContextMenu.Items.Add(refreshItem);
                windowContextMenu.Items.Add(new Separator());
                windowContextMenu.Items.Add(statsItem);

                windowContextMenu.Placement = PlacementMode.MousePoint;
                windowContextMenu.IsOpen = true;
            }
            catch { }
        }

        private void ShowSystemStatistics()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string usersQuery = "SELECT COUNT(*) FROM Users";
                    string productsQuery = "SELECT COUNT(*) FROM Products";
                    string ordersQuery = "SELECT COUNT(*) FROM Orders WHERE Status = 'Delivered'";
                    string revenueQuery = "SELECT ISNULL(SUM(TotalAmount), 0) FROM Orders WHERE Status = 'Delivered'";

                    int userCount, productCount, orderCount;
                    decimal totalRevenue;

                    using (var command = new SqlCommand(usersQuery, connection))
                    {
                        userCount = (int)command.ExecuteScalar();
                    }

                    using (var command = new SqlCommand(productsQuery, connection))
                    {
                        productCount = (int)command.ExecuteScalar();
                    }

                    using (var command = new SqlCommand(ordersQuery, connection))
                    {
                        orderCount = (int)command.ExecuteScalar();
                    }

                    using (var command = new SqlCommand(revenueQuery, connection))
                    {
                        totalRevenue = (decimal)command.ExecuteScalar();
                    }

                    string stats = $"📊 СИСТЕМНАЯ СТАТИСТИКА\n\n" +
                                  $"👤 Пользователей: {userCount}\n" +
                                  $"🛍️ Товаров: {productCount}\n" +
                                  $"📦 Заказов: {orderCount}\n" +
                                  $"💰 Общая выручка: {totalRevenue:N0} ₽\n" +
                                  $"📅 Дата: {DateTime.Now:dd.MM.yyyy}";

                    MessageBox.Show(stats, "Статистика системы",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка получения статистики: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            try
            {
                this.DragMove();
            }
            catch { }
        }

        private void UsersDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Можно оставить пустым, если функциональность не требуется
        }
    }
}
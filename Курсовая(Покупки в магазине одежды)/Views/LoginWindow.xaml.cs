using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using Курсовая_Покупки_в_магазине_одежды_.Services;
using Курсовая_Покупки_в_магазине_одежды_.Data;
using Курсовая_Покупки_в_магазине_одежды_.Models;
using System.Threading.Tasks;

namespace Курсовая_Покупки_в_магазине_одежды_.Views
{
    public partial class LoginWindow : Window
    {
        private bool _isPasswordVisible = false;
        private UserService _userService;

        public LoginWindow()
        {
            InitializeComponent();

            _userService = new UserService();

            StartAnimations();

            Loaded += (s, e) => UsernameTextBox.Focus();

            CheckDatabaseConnection();
        }

        private void CheckDatabaseConnection()
        {
            try
            {
                bool isConnected = DatabaseContext.TestConnection();

                if (!isConnected)
                {
                    MessageBoxResult result = MessageBox.Show(
                        "Не удалось подключиться к базе данных. Хотите создать новую базу с тестовыми данными?",
                        "Настройка базы данных",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);

                    if (result == MessageBoxResult.Yes)
                    {
                        DatabaseContext.InitializeDatabase();
                    }
                    else
                    {
                        MessageBox.Show("Работаем без базы данных. Используются тестовые пользователи.", "Информация",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при проверке базы данных: {ex.Message}\nИспользуются тестовые пользователи.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void StartAnimations()
        {
            var anim1 = (Storyboard)FindResource("FloatAnimation1");
            var anim2 = (Storyboard)FindResource("FloatAnimation2");
            var anim3 = (Storyboard)FindResource("FloatAnimation3");

            anim1?.Begin();
            anim2?.Begin();
            anim3?.Begin();
        }

        private void UsernameTextBox_GotFocus(object sender, RoutedEventArgs e)
        {
            UsernamePlaceholder.Visibility = Visibility.Collapsed;
        }

        private void UsernameTextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(UsernameTextBox.Text))
            {
                UsernamePlaceholder.Visibility = Visibility.Visible;
            }
        }

        private void UsernameTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            UsernamePlaceholder.Visibility = string.IsNullOrWhiteSpace(UsernameTextBox.Text)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private void PasswordBox_GotFocus(object sender, RoutedEventArgs e)
        {
            PasswordPlaceholder.Visibility = Visibility.Collapsed;
            if (!_isPasswordVisible)
            {
                PasswordBox.Focus();
            }
        }

        private void PasswordBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(PasswordBox.Password) && !_isPasswordVisible)
            {
                PasswordPlaceholder.Visibility = Visibility.Visible;
            }
        }

        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (!_isPasswordVisible)
            {
                PasswordPlaceholder.Visibility = string.IsNullOrWhiteSpace(PasswordBox.Password)
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
        }

        private void VisiblePasswordBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isPasswordVisible)
            {
                PasswordPlaceholder.Visibility = string.IsNullOrWhiteSpace(VisiblePasswordBox.Text)
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
        }

        private void ShowPasswordButton_Click(object sender, RoutedEventArgs e)
        {
            _isPasswordVisible = !_isPasswordVisible;

            if (_isPasswordVisible)
            {
                VisiblePasswordBox.Text = PasswordBox.Password;
                VisiblePasswordBox.Visibility = Visibility.Visible;
                PasswordBox.Visibility = Visibility.Collapsed;
                ShowPasswordIcon.Text = "🔒";
                VisiblePasswordBox.Focus();
                VisiblePasswordBox.CaretIndex = VisiblePasswordBox.Text.Length;
            }
            else
            {
                PasswordBox.Password = VisiblePasswordBox.Text;
                PasswordBox.Visibility = Visibility.Visible;
                VisiblePasswordBox.Visibility = Visibility.Collapsed;
                ShowPasswordIcon.Text = "👁";
                PasswordBox.Focus();
                PasswordBox.GetType().GetMethod("Select", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    ?.Invoke(PasswordBox, new object[] { PasswordBox.Password.Length, 0 });
            }
        }
        private async void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            ErrorBorder.Visibility = Visibility.Collapsed;

            string username = UsernameTextBox.Text.Trim();
            string password = _isPasswordVisible ? VisiblePasswordBox.Text : PasswordBox.Password;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ShowError("Введите логин и пароль");
                return;
            }

            ShowLoading(true);

            try
            {
                var user = _userService.Authenticate(username, password);

                if (user != null)
                {
                    ApplicationService.CurrentUser = user;

                    UserSettings.SaveUserCredentials(username, password);

                    ShowSuccess("Успешный вход!");
                  
                    await Task.Delay(500);
                   
                    Window nextWindow;

                    if (user.Role?.ToLower() == "admin")
                    {
                        nextWindow = new MainWindow(user);
                    }

                    else if (user.Role?.ToLower() == "seller")
                    {
                        nextWindow = new SalesAppWindow(user); 
                    }
                    else
                    {
                        nextWindow = new ClientWindow(user);
                    }

                    nextWindow.Show();
                    this.Close();
                }
                else
                {
                    ShowError("Неверный логин или пароль");
                    ShowLoading(false);
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка авторизации: {ex.Message}");
                ShowLoading(false);
            }
        }

        private void GuestButton_Click(object sender, RoutedEventArgs e)
        {
            var guestWindow = new GuestWindow();
            guestWindow.Show();
            this.Close();
        }

        private void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            var registerWindow = new RegistrationWindow();
            registerWindow.Owner = this;
            registerWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;

            var result = registerWindow.ShowDialog();

            if (result == true && ApplicationService.CurrentUser != null)
            {
                this.DialogResult = true;
                this.Close();
            }
        }

        private void ShowError(string message)
        {
            ErrorText.Text = message;
            ErrorBorder.Visibility = Visibility.Visible;

            var animation = new DoubleAnimation
            {
                From = 0,
                To = 1,
                Duration = TimeSpan.FromSeconds(0.2)
            };

            ErrorBorder.BeginAnimation(OpacityProperty, animation);
        }

        private void ShowSuccess(string message)
        {
            ErrorText.Text = message;
            ErrorText.Foreground = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromArgb(255, 52, 199, 89));
            ErrorBorder.BorderBrush = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromArgb(255, 52, 199, 89));
            ErrorBorder.Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromArgb(20, 52, 199, 89));
            ErrorBorder.Visibility = Visibility.Visible;

            var fadeIn = new DoubleAnimation
            {
                From = 0,
                To = 1,
                Duration = TimeSpan.FromSeconds(0.2)
            };
            ErrorBorder.BeginAnimation(OpacityProperty, fadeIn);
        }

        private void ShowLoading(bool isLoading)
        {
            if (isLoading)
            {
                LoginButton.IsEnabled = false;
                LoginButton.Content = "ВХОД...";
                GuestButton.IsEnabled = false;
                var registerButton = FindName("RegisterButton") as Button;
                if (registerButton != null)
                {
                    registerButton.IsEnabled = false;
                }
            }
            else
            {
                LoginButton.IsEnabled = true;
                LoginButton.Content = "ВОЙТИ";
                GuestButton.IsEnabled = true;

                var registerButton = FindName("RegisterButton") as Button;
                if (registerButton != null)
                {
                    registerButton.IsEnabled = true;
                }
            }
        }

        private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                LoginButton_Click(sender, e);
            }
        }

        private void VisiblePasswordBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                LoginButton_Click(sender, e);
            }
        }

        private void UsernameTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                if (_isPasswordVisible)
                    VisiblePasswordBox.Focus();
                else
                    PasswordBox.Focus();
            }
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (ApplicationService.CurrentUser == null)
            {
                var result = MessageBox.Show("Вы действительно хотите выйти из программы?",
                    "Подтверждение выхода",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.No)
                {
                    e.Cancel = true;
                }
                else
                {
                    Application.Current.Shutdown();
                }
            }
        }

        private void btnTestDB_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (DatabaseContext.TestConnection())
                {
                    MessageBox.Show("✅ Подключение к базе данных успешно!", "Тест подключения",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Ошибка подключения: {ex.Message}", "Тест подключения",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
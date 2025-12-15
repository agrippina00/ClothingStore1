using System.Windows;
using Курсовая_Покупки_в_магазине_одежды_.Services;
using Курсовая_Покупки_в_магазине_одежды_.Models;
using System.Text.RegularExpressions;
using System;
using System.Windows.Input;
using System.Windows.Media.Animation;

namespace Курсовая_Покупки_в_магазине_одежды_.Views
{
    public partial class RegistrationWindow : Window
    {
        private UserService _userService;

        public RegistrationWindow()
        {
            InitializeComponent();
            _userService = new UserService();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            var fadeIn = new DoubleAnimation
            {
                From = 0,
                To = 1,
                Duration = TimeSpan.FromSeconds(0.3)
            };
            this.BeginAnimation(OpacityProperty, fadeIn);

            UsernameTextBox.Focus();
        }

        private async void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            ErrorBorder.Visibility = Visibility.Collapsed;

            if (!ValidateInput())
                return;

            var registrationModel = new RegistrationModel
            {
                Username = UsernameTextBox.Text.Trim(),
                Password = PasswordBox.Password,
                ConfirmPassword = ConfirmPasswordBox.Password,
                FullName = FullNameTextBox.Text.Trim(),
                Email = EmailTextBox.Text.Trim(),
                Role = "Client"
            };

            RegisterButton.IsEnabled = false;
            RegisterButton.Content = "Регистрация...";

            try
            {
                var result = _userService.Register(registrationModel);

                if (result.UserId > 0)
                {
                    var registeredUser = _userService.GetUserById(result.UserId);

                    if (registeredUser != null)
                    {
                        ApplicationService.CurrentUser = registeredUser;

                        ShowSuccess("Аккаунт успешно создан!\nВыполняется вход...");

                        await System.Threading.Tasks.Task.Delay(1500);

                        var fadeOut = new DoubleAnimation
                        {
                            From = 1,
                            To = 0,
                            Duration = TimeSpan.FromSeconds(0.3)
                        };

                        fadeOut.Completed += (s, args) =>
                        {
                            this.Close();
                        };

                        this.BeginAnimation(OpacityProperty, fadeOut);
                    }
                    else
                    {
                        ShowError("Ошибка при получении данных пользователя");
                    }
                }
                else
                {
                    ShowError(result.Message);
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка: {ex.Message}");
            }
            finally
            {
                RegisterButton.IsEnabled = true;
                RegisterButton.Content = "Создать аккаунт";
            }
        }

        private bool ValidateInput()
        {
            if (string.IsNullOrWhiteSpace(UsernameTextBox.Text))
            {
                ShowError("Введите имя пользователя");
                UsernameTextBox.Focus();
                return false;
            }

            if (UsernameTextBox.Text.Length < 3)
            {
                ShowError("Имя пользователя должно содержать не менее 3 символов");
                UsernameTextBox.Focus();
                return false;
            }

            if (!_userService.IsUsernameAvailable(UsernameTextBox.Text.Trim()))
            {
                ShowError("Имя пользователя уже занято");
                UsernameTextBox.Focus();
                return false;
            }

            // Проверка пароля
            if (string.IsNullOrWhiteSpace(PasswordBox.Password))
            {
                ShowError("Введите пароль");
                PasswordBox.Focus();
                return false;
            }

            if (PasswordBox.Password.Length < 6)
            {
                ShowError("Пароль должен содержать не менее 6 символов");
                PasswordBox.Focus();
                return false;
            }

            if (PasswordBox.Password != ConfirmPasswordBox.Password)
            {
                ShowError("Пароли не совпадают");
                ConfirmPasswordBox.Focus();
                return false;
            }

            // Проверка ФИО
            if (string.IsNullOrWhiteSpace(FullNameTextBox.Text))
            {
                ShowError("Введите полное имя");
                FullNameTextBox.Focus();
                return false;
            }

            // Проверка email
            if (string.IsNullOrWhiteSpace(EmailTextBox.Text))
            {
                ShowError("Введите электронную почту");
                EmailTextBox.Focus();
                return false;
            }

            if (!IsValidEmail(EmailTextBox.Text))
            {
                ShowError("Введите корректный адрес электронной почты");
                EmailTextBox.Focus();
                return false;
            }

            if (_userService.EmailExists(EmailTextBox.Text.Trim()))
            {
                ShowError("Электронная почта уже зарегистрирована");
                EmailTextBox.Focus();
                return false;
            }

            return true;
        }

        private bool IsValidEmail(string email)
        {
            try
            {
                var regex = new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");
                return regex.IsMatch(email);
            }
            catch
            {
                return false;
            }
        }

        private void ShowError(string message)
        {
            ErrorMessage.Text = message;
            ErrorBorder.Visibility = Visibility.Visible;

            var fadeIn = new DoubleAnimation
            {
                From = 0,
                To = 1,
                Duration = TimeSpan.FromSeconds(0.2)
            };
            ErrorBorder.BeginAnimation(OpacityProperty, fadeIn);
        }

        private void ShowSuccess(string message)
        {
            ErrorMessage.Text = message;
            ErrorMessage.Foreground = new System.Windows.Media.SolidColorBrush(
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

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            var fadeOut = new DoubleAnimation
            {
                From = 1,
                To = 0,
                Duration = TimeSpan.FromSeconds(0.3)
            };
            fadeOut.Completed += (s, args) =>
            {
                this.DialogResult = false;
                this.Close();
            };
            this.BeginAnimation(OpacityProperty, fadeOut);
        }

        private void TextBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            if (ErrorBorder.Visibility == Visibility.Visible)
            {
                ErrorBorder.Visibility = Visibility.Collapsed;
            }
        }

        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (ErrorBorder.Visibility == Visibility.Visible)
            {
                ErrorBorder.Visibility = Visibility.Collapsed;
            }
        }

 
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (e.Key == Key.Enter)
            {
                if (UsernameTextBox.IsFocused)
                {
                    PasswordBox.Focus();
                }
                else if (PasswordBox.IsFocused)
                {
                    ConfirmPasswordBox.Focus();
                }
                else if (ConfirmPasswordBox.IsFocused)
                {
                    FullNameTextBox.Focus();
                }
                else if (FullNameTextBox.IsFocused)
                {
                    EmailTextBox.Focus();
                }
                else if (EmailTextBox.IsFocused)
                {
                    RegisterButton_Click(this, e);
                }
            }
            else if (e.Key == Key.Escape)
            {
                BackButton_Click(this, e);
            }
        }

        
        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                this.DragMove();
            }
        }
    }
}
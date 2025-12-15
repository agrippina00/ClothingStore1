using System.Windows;
using Курсовая_Покупки_в_магазине_одежды_.Views;

namespace Курсовая_Покупки_в_магазине_одежды_
{
    public partial class App : Application
    {
        private void Application_Startup(object sender, StartupEventArgs e)
        {
            // Показываем окно входа при запуске
            var loginWindow = new LoginWindow();
            loginWindow.Show();
        }
    }
}
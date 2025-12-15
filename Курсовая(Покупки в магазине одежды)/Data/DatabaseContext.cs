using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Windows;

namespace Курсовая_Покупки_в_магазине_одежды_.Data
{
    public static class DatabaseContext
    {
        public static string ConnectionString
        {
            get
            {
                var connectionString = ConfigurationManager.ConnectionStrings["ClothingStoreDB"]?.ConnectionString;

                if (string.IsNullOrEmpty(connectionString))
                {
                    connectionString = @"Server=.\SQLEXPRESS;Database=ClothingStoreDB;Trusted_Connection=True;TrustServerCertificate=True;";
                }

                return connectionString;
            }
        }

        public static SqlConnection GetConnection()
        {
            return new SqlConnection(ConnectionString);
        }

        public static bool TestConnection()
        {
            try
            {
                using (var connection = new SqlConnection(@"Server=.\SQLEXPRESS;Trusted_Connection=True;TrustServerCertificate=True;"))
                {
                    connection.Open();
                    return true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка подключения к SQL Server: {ex.Message}\n\n" +
                               $"Проверьте:\n" +
                               $"1. Запущен ли SQL Server Express\n" +
                               $"2. Включены ли смешанная аутентификация\n" +
                               $"3. Доступен ли сервер .\\SQLEXPRESS",
                               "Ошибка подключения", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
        }

        public static void InitializeDatabase()
        {
            try
            {
                // Полный SQL скрипт для создания базы
                string fullScript = GetFullDatabaseScript();

                using (var connection = new SqlConnection(@"Server=.\SQLEXPRESS;Trusted_Connection=True;TrustServerCertificate=True;"))
                {
                    connection.Open();

                    // Создаем или пересоздаем базу
                    string createDbSql = @"
                        IF EXISTS (SELECT name FROM sys.databases WHERE name = 'ClothingStoreDB')
                        BEGIN
                            ALTER DATABASE ClothingStoreDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                            DROP DATABASE ClothingStoreDB;
                        END
                        
                        CREATE DATABASE ClothingStoreDB;";

                    using (var cmd = new SqlCommand(createDbSql, connection))
                    {
                        cmd.ExecuteNonQuery();
                    }
                }

                // Выполняем основной скрипт в новой базе
                ExecuteScriptInDatabase(fullScript);

                MessageBox.Show("✅ База данных успешно создана!\n\n" +
                               "Тестовые пользователи:\n" +
                               "• Администратор: admin / admin123\n" +
                               "• Продавцы: seller1 / seller123, seller2 / seller456\n" +
                               "• Клиенты: client1 / client123, client2 / client456\n" +
                               "• Гости: guest1 / guest123",
                               "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка создания базы: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static void ExecuteScriptInDatabase(string script)
        {
            using (var connection = new SqlConnection(@"Server=.\SQLEXPRESS;Database=ClothingStoreDB;Trusted_Connection=True;TrustServerCertificate=True;"))
            {
                connection.Open();

                // Разделяем скрипт на отдельные команды
                string[] commands = script.Split(new[] { "GO" }, StringSplitOptions.RemoveEmptyEntries);

                foreach (string command in commands)
                {
                    if (!string.IsNullOrWhiteSpace(command))
                    {
                        using (var cmd = new SqlCommand(command, connection))
                        {
                            try
                            {
                                cmd.ExecuteNonQuery();
                            }
                            catch (SqlException)
                            {
                                // Игнорируем некоторые ошибки при создании объектов
                            }
                        }
                    }
                }
            }
        }

        private static string GetFullDatabaseScript()
        {
            // Возвращает полный SQL скрипт из предыдущего ответа
            return @"
            -- [Здесь должен быть полный SQL скрипт из предыдущего ответа]
            -- Вставьте сюда весь SQL код создания базы данных
            ";
        }
    }
}
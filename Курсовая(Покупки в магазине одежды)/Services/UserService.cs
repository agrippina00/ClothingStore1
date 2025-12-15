using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using Курсовая_Покупки_в_магазине_одежды_.Models;

namespace Курсовая_Покупки_в_магазине_одежды_.Services
{
    public class UserService
    {
        private readonly string _connectionString;

        public UserService()
        {
            _connectionString = "Data Source=.\\SQLEXPRESS;Initial Catalog=ClothingStoreDB;Integrated Security=True;TrustServerCertificate=True;";
        }

        // Аутентификация пользователя
        public User Authenticate(string username, string password)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    // Используем хранимую процедуру CheckLogin, которая есть в базе
                    using (var command = new SqlCommand("CheckLogin", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;
                        command.Parameters.AddWithValue("@Username", username);
                        command.Parameters.AddWithValue("@Password", password);

                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                var user = new User
                                {
                                    Id = reader.GetInt32(reader.GetOrdinal("Id")),
                                    Username = reader.GetString(reader.GetOrdinal("Username")),
                                    Password = reader.GetString(reader.GetOrdinal("Password")),
                                    FullName = reader["FullName"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("FullName")) : null,
                                    Role = reader.GetString(reader.GetOrdinal("Role")),
                                    Email = reader["Email"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("Email")) : null,
                                    IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                                    CreatedDate = reader.GetDateTime(reader.GetOrdinal("CreatedDate"))
                                };

                                return user;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка аутентификации: {ex.Message}");
                return null;
            }

            return null;
        }

        // Регистрация нового пользователя
        public (int UserId, string Message) Register(RegistrationModel registration)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    // Используем хранимую процедуру RegisterUser
                    using (var command = new SqlCommand("RegisterUser", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;
                        command.Parameters.AddWithValue("@Username", registration.Username);
                        command.Parameters.AddWithValue("@Password", registration.Password);
                        command.Parameters.AddWithValue("@FullName",
                            string.IsNullOrEmpty(registration.FullName) ? DBNull.Value : (object)registration.FullName);
                        command.Parameters.AddWithValue("@Email",
                            string.IsNullOrEmpty(registration.Email) ? DBNull.Value : (object)registration.Email);

                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                int userId = reader.GetInt32(reader.GetOrdinal("UserId"));
                                string message = reader.GetString(reader.GetOrdinal("Message"));
                                return (userId, message);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return (-1, $"Ошибка регистрации: {ex.Message}");
            }

            return (-1, "Неизвестная ошибка при регистрации");
        }

        // Получение информации о пользователе по ID
        public User GetUserById(int userId)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string sql = @"
                        SELECT 
                            Id, 
                            Username, 
                            Password, 
                            FullName, 
                            Role, 
                            Email, 
                            IsActive, 
                            CreatedDate
                        FROM Users 
                        WHERE Id = @Id";

                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@Id", userId);

                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new User
                                {
                                    Id = reader.GetInt32(reader.GetOrdinal("Id")),
                                    Username = reader.GetString(reader.GetOrdinal("Username")),
                                    Password = reader.GetString(reader.GetOrdinal("Password")),
                                    FullName = reader["FullName"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("FullName")) : null,
                                    Role = reader.GetString(reader.GetOrdinal("Role")),
                                    Email = reader["Email"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("Email")) : null,
                                    IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                                    CreatedDate = reader.GetDateTime(reader.GetOrdinal("CreatedDate"))
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка получения пользователя по ID: {ex.Message}");
            }

            return null;
        }

        // Проверка доступности логина
        public bool IsUsernameAvailable(string username)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                using (var command = new SqlCommand("SELECT COUNT(*) FROM Users WHERE Username = @Username", connection))
                {
                    command.Parameters.AddWithValue("@Username", username);
                    connection.Open();
                    int count = (int)command.ExecuteScalar();
                    return count == 0;
                }
            }
            catch
            {
                return false;
            }
        }

        // Проверка существования логина
        public bool UsernameExists(string username)
        {
            return !IsUsernameAvailable(username);
        }

        // Проверка существования email
        public bool EmailExists(string email)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                using (var command = new SqlCommand("SELECT COUNT(*) FROM Users WHERE Email = @Email", connection))
                {
                    command.Parameters.AddWithValue("@Email", email);
                    connection.Open();
                    int count = (int)command.ExecuteScalar();
                    return count > 0;
                }
            }
            catch
            {
                return false;
            }
        }

        // Получить всех пользователей
        public List<User> GetAllUsers()
        {
            var users = new List<User>();

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string sql = @"
                        SELECT 
                            Id, 
                            Username, 
                            Password, 
                            FullName, 
                            Role, 
                            Email, 
                            IsActive, 
                            CreatedDate
                        FROM Users 
                        ORDER BY Role, Username";

                    using (var command = new SqlCommand(sql, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            try
                            {
                                var user = new User
                                {
                                    Id = reader.GetInt32(reader.GetOrdinal("Id")),
                                    Username = reader.GetString(reader.GetOrdinal("Username")),
                                    Password = reader.GetString(reader.GetOrdinal("Password")),
                                    FullName = reader["FullName"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("FullName")) : "",
                                    Role = reader.GetString(reader.GetOrdinal("Role")),
                                    Email = reader["Email"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("Email")) : "",
                                    IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                                    CreatedDate = reader.GetDateTime(reader.GetOrdinal("CreatedDate"))
                                };

                                users.Add(user);
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine($"Ошибка чтения пользователя: {ex.Message}");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка получения пользователей: {ex.Message}");
            }

            return users;
        }

        // Получить пользователей по роли
        public List<User> GetUsersByRole(string role)
        {
            var users = new List<User>();

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string sql = @"
                        SELECT 
                            Id, 
                            Username, 
                            Password, 
                            FullName, 
                            Role, 
                            Email, 
                            IsActive, 
                            CreatedDate
                        FROM Users 
                        WHERE Role = @Role
                        ORDER BY FullName";

                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@Role", role);

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var user = new User
                                {
                                    Id = reader.GetInt32(reader.GetOrdinal("Id")),
                                    Username = reader.GetString(reader.GetOrdinal("Username")),
                                    Password = reader.GetString(reader.GetOrdinal("Password")),
                                    FullName = reader["FullName"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("FullName")) : "",
                                    Role = reader.GetString(reader.GetOrdinal("Role")),
                                    Email = reader["Email"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("Email")) : "",
                                    IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                                    CreatedDate = reader.GetDateTime(reader.GetOrdinal("CreatedDate"))
                                };

                                users.Add(user);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка получения пользователей по роли: {ex.Message}");
            }

            return users;
        }

        // Добавить пользователя (для админки)
        public bool AddUser(User user)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    // Проверяем уникальность логина
                    if (UsernameExists(user.Username))
                    {
                        return false;
                    }

                    // Добавляем пользователя
                    string sql = @"
                        INSERT INTO Users 
                        (Username, Password, FullName, Role, Email, IsActive, CreatedDate) 
                        VALUES 
                        (@Username, @Password, @FullName, @Role, @Email, @IsActive, GETDATE())";

                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@Username", user.Username);
                        command.Parameters.AddWithValue("@Password", user.Password);
                        command.Parameters.AddWithValue("@FullName",
                            string.IsNullOrEmpty(user.FullName) ? DBNull.Value : (object)user.FullName);
                        command.Parameters.AddWithValue("@Role", user.Role);
                        command.Parameters.AddWithValue("@Email",
                            string.IsNullOrEmpty(user.Email) ? DBNull.Value : (object)user.Email);
                        command.Parameters.AddWithValue("@IsActive", user.IsActive);

                        int rowsAffected = command.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка добавления пользователя: {ex.Message}");
                return false;
            }
        }

        // Обновить информацию о пользователе (ВСЕ ПОЛЯ включая РОЛЬ)
        public bool UpdateUser(User user)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    // Обновляем ВСЕ поля, включая роль
                    string sql = @"
                        UPDATE Users 
                        SET FullName = @FullName, 
                            Email = @Email, 
                            Username = @Username
                        WHERE Id = @Id";

                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@Id", user.Id);
                        command.Parameters.AddWithValue("@FullName",
                            string.IsNullOrEmpty(user.FullName) ? DBNull.Value : (object)user.FullName);
                        command.Parameters.AddWithValue("@Email",
                            string.IsNullOrEmpty(user.Email) ? DBNull.Value : (object)user.Email);
                        command.Parameters.AddWithValue("@Username",
                            string.IsNullOrEmpty(user.Username) ? DBNull.Value : (object)user.Username);

                        int rowsAffected = command.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка обновления пользователя: {ex.Message}");
                return false;
            }
        }

        // Новый метод: Изменить только роль пользователя
        // Измените метод UpdateUserRole в UserService.cs:
        public bool UpdateUserRole(int userId, string newRole)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    // Проверяем, что роль валидна
                    if (!IsValidRole(newRole))
                    {
                        return false;
                    }

                    // УПРОЩЕННЫЙ ЗАПРОС - без UpdatedDate
                    string sql = @"
                UPDATE Users 
                SET Role = @Role
                WHERE Id = @Id";

                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@Id", userId);
                        command.Parameters.AddWithValue("@Role", newRole);

                        int rowsAffected = command.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка изменения роли пользователя: {ex.Message}");
                return false;
            }
        }

        // Проверка валидности роли
        private bool IsValidRole(string role)
        {
            return role == "Admin" || role == "Seller" || role == "Client";
        }

        // Удалить пользователя
        public bool DeleteUser(int userId)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    // Проверяем, есть ли у пользователя заказы
                    string checkOrdersSql = @"
                        SELECT COUNT(*) 
                        FROM Orders 
                        WHERE SellerId = @UserId OR UserId = @UserId";

                    using (var checkCmd = new SqlCommand(checkOrdersSql, connection))
                    {
                        checkCmd.Parameters.AddWithValue("@UserId", userId);
                        int orderCount = (int)checkCmd.ExecuteScalar();

                        if (orderCount > 0)
                        {
                            // Не удаляем, а деактивируем
                            string deactivateSql = "UPDATE Users SET IsActive = 0 WHERE Id = @Id";
                            using (var deactivateCmd = new SqlCommand(deactivateSql, connection))
                            {
                                deactivateCmd.Parameters.AddWithValue("@Id", userId);
                                deactivateCmd.ExecuteNonQuery();
                                return true;
                            }
                        }
                    }

                    // Если заказов нет, удаляем пользователя
                    string deleteSql = "DELETE FROM Users WHERE Id = @Id";
                    using (var command = new SqlCommand(deleteSql, connection))
                    {
                        command.Parameters.AddWithValue("@Id", userId);
                        int rowsAffected = command.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка удаления пользователя: {ex.Message}");
                return false;
            }
        }

        // Изменить пароль
        public bool ChangePassword(int userId, string newPassword)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                using (var command = new SqlCommand("UPDATE Users SET Password = @Password WHERE Id = @Id", connection))
                {
                    command.Parameters.AddWithValue("@Id", userId);
                    command.Parameters.AddWithValue("@Password", newPassword);
                    connection.Open();
                    int rowsAffected = command.ExecuteNonQuery();
                    return rowsAffected > 0;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка изменения пароля: {ex.Message}");
                return false;
            }
        }

        // Получить статистику продавца
        public (int OrdersCount, decimal TotalSales) GetSellerStats(int sellerId, DateTime? startDate = null, DateTime? endDate = null)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string sql = @"
                        SELECT 
                            COUNT(*) as OrdersCount,
                            ISNULL(SUM(TotalAmount), 0) as TotalSales
                        FROM Orders 
                        WHERE SellerId = @SellerId 
                          AND Status = 'Delivered'";

                    if (startDate.HasValue)
                    {
                        sql += " AND OrderDate >= @StartDate";
                    }

                    if (endDate.HasValue)
                    {
                        sql += " AND OrderDate <= @EndDate";
                    }

                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@SellerId", sellerId);

                        if (startDate.HasValue)
                        {
                            command.Parameters.AddWithValue("@StartDate", startDate.Value);
                        }

                        if (endDate.HasValue)
                        {
                            command.Parameters.AddWithValue("@EndDate", endDate.Value);
                        }

                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                int ordersCount = reader["OrdersCount"] != DBNull.Value ? Convert.ToInt32(reader["OrdersCount"]) : 0;
                                decimal totalSales = reader["TotalSales"] != DBNull.Value ? Convert.ToDecimal(reader["TotalSales"]) : 0;

                                return (ordersCount, totalSales);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка получения статистики продавца: {ex.Message}");
            }

            return (0, 0);
        }

        // Проверка подключения к базе данных
        public bool TestConnection()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    return connection.State == ConnectionState.Open;
                }
            }
            catch
            {
                return false;
            }
        }

        // НОВЫЙ МЕТОД: Получить пользователя по имени пользователя
        public User GetUserByUsername(string username)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string sql = @"
                        SELECT 
                            Id, 
                            Username, 
                            Password, 
                            FullName, 
                            Role, 
                            Email, 
                            IsActive, 
                            CreatedDate
                        FROM Users 
                        WHERE Username = @Username";

                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@Username", username);

                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new User
                                {
                                    Id = reader.GetInt32(reader.GetOrdinal("Id")),
                                    Username = reader.GetString(reader.GetOrdinal("Username")),
                                    Password = reader.GetString(reader.GetOrdinal("Password")),
                                    FullName = reader["FullName"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("FullName")) : null,
                                    Role = reader.GetString(reader.GetOrdinal("Role")),
                                    Email = reader["Email"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("Email")) : null,
                                    IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                                    CreatedDate = reader.GetDateTime(reader.GetOrdinal("CreatedDate"))
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка получения пользователя по имени: {ex.Message}");
            }

            return null;
        }

        // НОВЫЙ МЕТОД: Поиск пользователей
        public List<User> SearchUsers(string searchText)
        {
            var users = new List<User>();

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string sql = @"
                        SELECT 
                            Id, 
                            Username, 
                            Password, 
                            FullName, 
                            Role, 
                            Email, 
                            IsActive, 
                            CreatedDate
                        FROM Users 
                        WHERE Username LIKE @SearchText 
                           OR FullName LIKE @SearchText 
                           OR Email LIKE @SearchText
                        ORDER BY Username";

                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@SearchText", $"%{searchText}%");

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var user = new User
                                {
                                    Id = reader.GetInt32(reader.GetOrdinal("Id")),
                                    Username = reader.GetString(reader.GetOrdinal("Username")),
                                    Password = reader.GetString(reader.GetOrdinal("Password")),
                                    FullName = reader["FullName"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("FullName")) : "",
                                    Role = reader.GetString(reader.GetOrdinal("Role")),
                                    Email = reader["Email"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("Email")) : "",
                                    IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                                    CreatedDate = reader.GetDateTime(reader.GetOrdinal("CreatedDate"))
                                };

                                users.Add(user);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка поиска пользователей: {ex.Message}");
            }

            return users;
        }
    }
}
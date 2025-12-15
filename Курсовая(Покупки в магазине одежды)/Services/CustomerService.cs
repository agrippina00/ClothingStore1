using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Windows;
using Курсовая_Покупки_в_магазине_одежды_.Data;
using Курсовая_Покупки_в_магазине_одежды_.Models;

namespace Курсовая_Покупки_в_магазине_одежды_.Services
{
    public class CustomerService
    {
        public List<Customer> GetAllCustomers()
        {
            var customers = new List<Customer>();

            try
            {
                using (var connection = DatabaseContext.GetConnection())
                {
                    connection.Open();

                    // Если у вас таблица Users вместо Customers
                    string query = @"
                        SELECT 
                            Id,
                            Username,
                            Email,
                            CreatedDate
                        FROM Users 
                        ORDER BY Username";

                    using (var cmd = new SqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            customers.Add(new Customer
                            {
                                CustomerId = Convert.ToInt32(reader["Id"]),
                                Username = reader["Username"]?.ToString() ?? "",
                                FirstName = reader["Username"]?.ToString() ?? "", // Для совместимости
                                Email = reader["Email"]?.ToString() ?? "",
                                RegistrationDate = Convert.ToDateTime(reader["CreatedDate"])
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки клиентов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }

            return customers;
        }

        public Customer GetCustomerById(int id)
        {
            try
            {
                using (var connection = DatabaseContext.GetConnection())
                {
                    connection.Open();

                    string query = @"
                        SELECT * FROM Users 
                        WHERE Id = @Id";

                    using (var cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@Id", id);

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new Customer
                                {
                                    CustomerId = Convert.ToInt32(reader["Id"]),
                                    Username = reader["Username"]?.ToString() ?? "",
                                    FirstName = reader["Username"]?.ToString() ?? "",
                                    Email = reader["Email"]?.ToString() ?? "",
                                    RegistrationDate = Convert.ToDateTime(reader["CreatedDate"])
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка получения клиента: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }

            return null;
        }

        public bool AddCustomer(Customer customer)
        {
            try
            {
                using (var connection = DatabaseContext.GetConnection())
                {
                    connection.Open();

                    // Проверяем, есть ли уже пользователь с таким email
                    string checkQuery = "SELECT COUNT(*) FROM Users WHERE Email = @Email";
                    using (var checkCmd = new SqlCommand(checkQuery, connection))
                    {
                        checkCmd.Parameters.AddWithValue("@Email", customer.Email);
                        int count = Convert.ToInt32(checkCmd.ExecuteScalar());

                        if (count > 0)
                        {
                            MessageBox.Show($"Пользователь с email '{customer.Email}' уже существует!",
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return false;
                        }
                    }

                    // Проверяем, есть ли уже пользователь с таким Username
                    checkQuery = "SELECT COUNT(*) FROM Users WHERE Username = @Username";
                    using (var checkCmd = new SqlCommand(checkQuery, connection))
                    {
                        checkCmd.Parameters.AddWithValue("@Username", customer.Username);
                        int count = Convert.ToInt32(checkCmd.ExecuteScalar());

                        if (count > 0)
                        {
                            MessageBox.Show($"Пользователь с именем '{customer.Username}' уже существует!",
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return false;
                        }
                    }

                    string insertQuery = @"
                        INSERT INTO Users (Username, Email) 
                        VALUES (@Username, @Email)";

                    using (var cmd = new SqlCommand(insertQuery, connection))
                    {
                        cmd.Parameters.AddWithValue("@Username", customer.Username);
                        cmd.Parameters.AddWithValue("@Email", customer.Email);

                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка добавления клиента: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        // Добавьте эти недостающие методы
        public List<Customer> SearchCustomers(string searchText)
        {
            var customers = new List<Customer>();

            try
            {
                using (var connection = DatabaseContext.GetConnection())
                {
                    connection.Open();

                    string query = @"
                        SELECT * FROM Users 
                        WHERE Username LIKE @SearchText 
                           OR Email LIKE @SearchText
                        ORDER BY Username";

                    using (var cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@SearchText", "%" + searchText + "%");

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                customers.Add(new Customer
                                {
                                    CustomerId = Convert.ToInt32(reader["Id"]),
                                    Username = reader["Username"]?.ToString() ?? "",
                                    FirstName = reader["Username"]?.ToString() ?? "",
                                    Email = reader["Email"]?.ToString() ?? "",
                                    RegistrationDate = Convert.ToDateTime(reader["CreatedDate"])
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка поиска клиентов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }

            return customers;
        }

        public List<Customer> GetCustomerStatistics()
        {
            // Возвращает список клиентов со статистикой
            // Временно возвращаем пустой список
            return new List<Customer>();
        }

        public List<Customer> GetTopCustomers(int count = 10)
        {
            // Возвращает топ клиентов
            // Временно возвращаем пустой список
            return new List<Customer>();
        }

        public bool UpdateCustomer(Customer customer)
        {
            try
            {
                using (var connection = DatabaseContext.GetConnection())
                {
                    connection.Open();

                    string query = @"
                        UPDATE Users 
                        SET Username = @Username, 
                            Email = @Email
                        WHERE Id = @Id";

                    using (var cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@Id", customer.CustomerId);
                        cmd.Parameters.AddWithValue("@Username", customer.Username);
                        cmd.Parameters.AddWithValue("@Email", customer.Email);

                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка обновления клиента: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }
    }
}
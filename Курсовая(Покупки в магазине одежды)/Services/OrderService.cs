using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using Курсовая_Покупки_в_магазине_одежды_.Data;
using Курсовая_Покупки_в_магазине_одежды_.Models;
using System.Data.SqlClient;
using System.Configuration;


namespace Курсовая_Покупки_в_магазине_одежды_.Services
{
    public class OrderService
    {
        // Получить все заказы
        public List<Order> GetAllOrders()
        {
            var orders = new List<Order>();

            try
            {
                using (var connection = DatabaseContext.GetConnection())
                {
                    connection.Open();

                    string query = @"
                        SELECT 
                            o.OrderId,
                            o.CustomerId,
                            o.OrderDate,
                            o.TotalAmount,
                            o.Status,
                            o.PaymentMethod,
                            o.PaymentStatus,
                            c.FirstName + ' ' + c.LastName as CustomerName
                        FROM Orders o
                        LEFT JOIN Customers c ON o.CustomerId = c.CustomerId
                        ORDER BY o.OrderDate DESC";

                    using (var cmd = new SqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            orders.Add(new Order
                            {
                                OrderId = Convert.ToInt32(reader["OrderId"]),
                                CustomerId = reader["CustomerId"] != DBNull.Value ? Convert.ToInt32(reader["CustomerId"]) : (int?)null,
                                OrderDate = Convert.ToDateTime(reader["OrderDate"]),
                                TotalAmount = Convert.ToDecimal(reader["TotalAmount"]),
                                Status = reader["Status"]?.ToString() ?? "Pending",
                                PaymentMethod = reader["PaymentMethod"]?.ToString(),
                                PaymentStatus = reader["PaymentStatus"]?.ToString() ?? "Unpaid",
                                CustomerName = reader["CustomerName"]?.ToString() ?? "Гость"
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Ошибка загрузки заказов: {ex.Message}", "Ошибка",
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }

            return orders;
        }

        // Получить заказы по статусу
        public List<Order> GetOrdersByStatus(string status)
        {
            var orders = new List<Order>();

            try
            {
                using (var connection = DatabaseContext.GetConnection())
                {
                    connection.Open();

                    string query = @"
                        SELECT 
                            o.OrderId,
                            o.CustomerId,
                            o.OrderDate,
                            o.TotalAmount,
                            o.Status,
                            o.PaymentMethod,
                            o.PaymentStatus,
                            c.FirstName + ' ' + c.LastName as CustomerName
                        FROM Orders o
                        LEFT JOIN Customers c ON o.CustomerId = c.CustomerId
                        WHERE o.Status = @Status
                        ORDER BY o.OrderDate DESC";

                    using (var cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@Status", status);

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                orders.Add(new Order
                                {
                                    OrderId = Convert.ToInt32(reader["OrderId"]),
                                    CustomerId = reader["CustomerId"] != DBNull.Value ? Convert.ToInt32(reader["CustomerId"]) : (int?)null,
                                    OrderDate = Convert.ToDateTime(reader["OrderDate"]),
                                    TotalAmount = Convert.ToDecimal(reader["TotalAmount"]),
                                    Status = reader["Status"]?.ToString() ?? "Pending",
                                    CustomerName = reader["CustomerName"]?.ToString() ?? "Гость"
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Ошибка загрузки заказов: {ex.Message}", "Ошибка",
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }

            return orders;
        }

        // Создать новый заказ
        public bool CreateOrder(Order order)
        {
            try
            {
                using (var connection = DatabaseContext.GetConnection())
                {
                    connection.Open();

                    string query = @"
                        INSERT INTO Orders (CustomerId, OrderDate, TotalAmount, Status, PaymentMethod, PaymentStatus) 
                        VALUES (@CustomerId, @OrderDate, @TotalAmount, @Status, @PaymentMethod, @PaymentStatus);
                        SELECT SCOPE_IDENTITY();";

                    using (var cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@CustomerId", order.CustomerId.HasValue ? (object)order.CustomerId.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@OrderDate", order.OrderDate);
                        cmd.Parameters.AddWithValue("@TotalAmount", order.TotalAmount);
                        cmd.Parameters.AddWithValue("@Status", order.Status ?? "Pending");
                        cmd.Parameters.AddWithValue("@PaymentMethod", order.PaymentMethod ?? "");
                        cmd.Parameters.AddWithValue("@PaymentStatus", order.PaymentStatus ?? "Unpaid");

                        var newId = cmd.ExecuteScalar();
                        if (newId != null)
                        {
                            order.OrderId = Convert.ToInt32(newId);
                            return true;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Ошибка создания заказа: {ex.Message}", "Ошибка",
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }

            return false;
        }

        // Обновить статус заказа
        public bool UpdateOrderStatus(int orderId, string status)
        {
            try
            {
                using (var connection = DatabaseContext.GetConnection())
                {
                    connection.Open();

                    string query = "UPDATE Orders SET Status = @Status WHERE OrderId = @OrderId";

                    using (var cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@OrderId", orderId);
                        cmd.Parameters.AddWithValue("@Status", status);

                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Ошибка обновления статуса: {ex.Message}", "Ошибка",
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }

            return false;
        }

        // Получить статистику по заказам
        public Dictionary<string, object> GetOrderStatistics(DateTime? startDate = null, DateTime? endDate = null)
        {
            var stats = new Dictionary<string, object>();

            try
            {
                using (var connection = DatabaseContext.GetConnection())
                {
                    connection.Open();

                    string query = @"
                        SELECT 
                            COUNT(*) as TotalOrders,
                            SUM(TotalAmount) as TotalRevenue,
                            AVG(TotalAmount) as AvgOrderValue,
                            MIN(TotalAmount) as MinOrderValue,
                            MAX(TotalAmount) as MaxOrderValue,
                            COUNT(DISTINCT CustomerId) as UniqueCustomers
                        FROM Orders
                        WHERE (@StartDate IS NULL OR OrderDate >= @StartDate)
                          AND (@EndDate IS NULL OR OrderDate <= @EndDate)";

                    using (var cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@StartDate", startDate.HasValue ? (object)startDate.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@EndDate", endDate.HasValue ? (object)endDate.Value : DBNull.Value);

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                stats["TotalOrders"] = reader["TotalOrders"] != DBNull.Value ? reader["TotalOrders"] : 0;
                                stats["TotalRevenue"] = reader["TotalRevenue"] != DBNull.Value ? reader["TotalRevenue"] : 0;
                                stats["AvgOrderValue"] = reader["AvgOrderValue"] != DBNull.Value ? reader["AvgOrderValue"] : 0;
                                stats["MinOrderValue"] = reader["MinOrderValue"] != DBNull.Value ? reader["MinOrderValue"] : 0;
                                stats["MaxOrderValue"] = reader["MaxOrderValue"] != DBNull.Value ? reader["MaxOrderValue"] : 0;
                                stats["UniqueCustomers"] = reader["UniqueCustomers"] != DBNull.Value ? reader["UniqueCustomers"] : 0;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Ошибка получения статистики: {ex.Message}", "Ошибка",
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }

            return stats;
        }

        // Получить детали заказа
        public List<OrderDetail> GetOrderDetails(int orderId)
        {
            var details = new List<OrderDetail>();

            try
            {
                using (var connection = DatabaseContext.GetConnection())
                {
                    connection.Open();

                    string query = @"
                        SELECT 
                            od.OrderDetailId,
                            od.OrderId,
                            od.ProductId,
                            od.Quantity,
                            od.UnitPrice,
                            p.Name as ProductName
                        FROM OrderDetails od
                        INNER JOIN Products p ON od.ProductId = p.Id
                        WHERE od.OrderId = @OrderId";

                    using (var cmd = new SqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@OrderId", orderId);

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                details.Add(new OrderDetail
                                {
                                    OrderDetailId = Convert.ToInt32(reader["OrderDetailId"]),
                                    OrderId = Convert.ToInt32(reader["OrderId"]),
                                    ProductId = Convert.ToInt32(reader["ProductId"]),
                                    Quantity = Convert.ToInt32(reader["Quantity"]),
                                    UnitPrice = Convert.ToDecimal(reader["UnitPrice"]),
                                    ProductName = reader["ProductName"]?.ToString() ?? ""
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Ошибка загрузки деталей заказа: {ex.Message}", "Ошибка",
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }

            return details;
        }
    }
}
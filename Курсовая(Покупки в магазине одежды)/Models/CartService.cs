using System;
using System.Collections.Generic;
using System.Data.SqlClient;

namespace Курсовая_Покупки_в_магазине_одежды_.Services
{
    public class CartService
    {
        private readonly string _connectionString;

        public CartService()
        {
            _connectionString = ApplicationService.ConnectionString;
        }

        // Добавление товара в корзину
        public bool AddToCart(int userId, int productId, int quantity = 1, string size = null, string color = null)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string query = @"
                        IF EXISTS (SELECT 1 FROM Cart WHERE UserId = @UserId AND ProductId = @ProductId)
                        BEGIN
                            UPDATE Cart 
                            SET Quantity = Quantity + @Quantity,
                                UpdatedDate = GETDATE()
                            WHERE UserId = @UserId AND ProductId = @ProductId
                        END
                        ELSE
                        BEGIN
                            INSERT INTO Cart (UserId, ProductId, Quantity, Size, Color, AddedDate)
                            VALUES (@UserId, @ProductId, @Quantity, @Size, @Color, GETDATE())
                        END";

                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@UserId", userId);
                        command.Parameters.AddWithValue("@ProductId", productId);
                        command.Parameters.AddWithValue("@Quantity", quantity);
                        command.Parameters.AddWithValue("@Size", (object)size ?? DBNull.Value);
                        command.Parameters.AddWithValue("@Color", (object)color ?? DBNull.Value);

                        return command.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при добавлении в корзину: {ex.Message}");
                return false;
            }
        }

        // Обновление количества товара в корзине
        public bool UpdateCartItem(int userId, int productId, int newQuantity)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    if (newQuantity <= 0)
                    {
                        // Удаляем товар если количество <= 0
                        return RemoveFromCart(userId, productId);
                    }

                    string query = @"
                        UPDATE Cart 
                        SET Quantity = @Quantity,
                            UpdatedDate = GETDATE()
                        WHERE UserId = @UserId AND ProductId = @ProductId";

                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@UserId", userId);
                        command.Parameters.AddWithValue("@ProductId", productId);
                        command.Parameters.AddWithValue("@Quantity", newQuantity);

                        return command.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при обновлении корзины: {ex.Message}");
                return false;
            }
        }

        // Удаление товара из корзины
        public bool RemoveFromCart(int userId, int productId)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string query = "DELETE FROM Cart WHERE UserId = @UserId AND ProductId = @ProductId";

                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@UserId", userId);
                        command.Parameters.AddWithValue("@ProductId", productId);

                        return command.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при удалении из корзины: {ex.Message}");
                return false;
            }
        }

        // Получение корзины пользователя
        public List<CartItemData> GetUserCart(int userId)
        {
            var cartItems = new List<CartItemData>();

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string query = @"
                        SELECT 
                            c.Id as CartItemId,
                            c.ProductId,
                            p.Name as ProductName,
                            p.Description,
                            p.Price,
                            c.Quantity,
                            c.Size,
                            c.Color,
                            p.Stock as AvailableStock,
                            p.Brand,
                            p.IsAvailable,
                            (c.Quantity * p.Price) as TotalPrice,
                            c.AddedDate
                        FROM Cart c
                        INNER JOIN Products p ON c.ProductId = p.Id
                        WHERE c.UserId = @UserId
                        ORDER BY c.AddedDate DESC";

                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@UserId", userId);

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                cartItems.Add(new CartItemData
                                {
                                    CartItemId = reader.GetInt32(0),
                                    ProductId = reader.GetInt32(1),
                                    ProductName = reader.GetString(2),
                                    Description = reader.IsDBNull(3) ? "" : reader.GetString(3),
                                    Price = reader.GetDecimal(4),
                                    Quantity = reader.GetInt32(5),
                                    Size = reader.IsDBNull(6) ? null : reader.GetString(6),
                                    Color = reader.IsDBNull(7) ? null : reader.GetString(7),
                                    AvailableStock = reader.GetInt32(8),
                                    Brand = reader.IsDBNull(9) ? "" : reader.GetString(9),
                                    IsAvailable = reader.GetBoolean(10),
                                    TotalPrice = reader.GetDecimal(11),
                                    AddedDate = reader.GetDateTime(12)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при получении корзины: {ex.Message}");
            }

            return cartItems;
        }

        // Очистка всей корзины пользователя
        public bool ClearCart(int userId)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string query = "DELETE FROM Cart WHERE UserId = @UserId";

                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@UserId", userId);

                        return command.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при очистке корзины: {ex.Message}");
                return false;
            }
        }

        // Проверка наличия товара в корзине
        public bool ItemExistsInCart(int userId, int productId)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string query = "SELECT COUNT(1) FROM Cart WHERE UserId = @UserId AND ProductId = @ProductId";

                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@UserId", userId);
                        command.Parameters.AddWithValue("@ProductId", productId);

                        var result = (int)command.ExecuteScalar();
                        return result > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при проверке корзины: {ex.Message}");
                return false;
            }
        }

        // Получение количества определенного товара в корзине
        public int GetItemQuantity(int userId, int productId)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string query = "SELECT Quantity FROM Cart WHERE UserId = @UserId AND ProductId = @ProductId";

                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@UserId", userId);
                        command.Parameters.AddWithValue("@ProductId", productId);

                        var result = command.ExecuteScalar();
                        return result != null ? Convert.ToInt32(result) : 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при получении количества товара: {ex.Message}");
                return 0;
            }
        }

        public class CartItemData
        {
            public int CartItemId { get; set; }
            public int ProductId { get; set; }
            public string ProductName { get; set; }
            public string Description { get; set; }
            public decimal Price { get; set; }
            public int Quantity { get; set; }
            public string Size { get; set; }
            public string Color { get; set; }
            public int AvailableStock { get; set; }
            public string Brand { get; set; }
            public bool IsAvailable { get; set; }
            public decimal TotalPrice { get; set; }
            public DateTime AddedDate { get; set; }
        }
    }
}
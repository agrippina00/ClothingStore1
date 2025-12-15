using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using Курсовая_Покупки_в_магазине_одежды_.Models;

namespace Курсовая_Покупки_в_магазине_одежды_.Services
{
    public class ProductService
    {
        private readonly string _connectionString;

        public ProductService()
        {
            _connectionString = "Data Source=.\\SQLEXPRESS;Initial Catalog=ClothingStoreDB;Integrated Security=True;TrustServerCertificate=True;";
        }

        // Проверка подключения к базе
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
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка подключения: {ex.Message}");
                return false;
            }
        }

        // Получить все товары (исправленная версия)
        public List<Product> GetAllProducts(bool includeUnavailable = false)
        {
            var products = new List<Product>();

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    using (var command = new SqlCommand("GetAllProducts", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;
                        command.Parameters.AddWithValue("@IncludeUnavailable", includeUnavailable);

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var product = new Product
                                {
                                    Id = reader.GetInt32(reader.GetOrdinal("Id")),
                                    SKU = reader.GetString(reader.GetOrdinal("SKU")),
                                    Name = reader.GetString(reader.GetOrdinal("Name")),
                                    CategoryId = reader["CategoryId"] != DBNull.Value ? reader.GetInt32(reader.GetOrdinal("CategoryId")) : (int?)null,
                                    Category = reader["CategoryName"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("CategoryName")) : "Без категории",
                                    Description = reader["Description"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("Description")) : "",
                                    Price = reader.GetDecimal(reader.GetOrdinal("Price")),
                                    CostPrice = reader["CostPrice"] != DBNull.Value ? reader.GetDecimal(reader.GetOrdinal("CostPrice")) : (decimal?)null,
                                    Stock = reader.GetInt32(reader.GetOrdinal("Stock")),
                                    MinStockLevel = reader["MinStockLevel"] != DBNull.Value ? reader.GetInt32(reader.GetOrdinal("MinStockLevel")) : (int?)null,
                                    Size = reader["Size"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("Size")) : "",
                                    Color = reader["Color"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("Color")) : "",
                                    Brand = reader["Brand"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("Brand")) : "",
                                    Material = reader["Material"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("Material")) : "",
                                    Gender = reader["Gender"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("Gender")) : "",
                                    IsAvailable = reader.GetBoolean(reader.GetOrdinal("IsAvailable")),
                                    IsNew = reader.GetBoolean(reader.GetOrdinal("IsNew")),
                                    Discount = reader["Discount"] != DBNull.Value ? reader.GetDecimal(reader.GetOrdinal("Discount")) : (decimal?)null,
                                    Rating = reader["Rating"] != DBNull.Value ? reader.GetDecimal(reader.GetOrdinal("Rating")) : (decimal?)null,
                                    CreatedDate = reader.GetDateTime(reader.GetOrdinal("CreatedDate")),
                                    UpdatedDate = reader["UpdatedDate"] != DBNull.Value ? reader.GetDateTime(reader.GetOrdinal("UpdatedDate")) : (DateTime?)null
                                };

                                product.UpdateStockStatus();
                                products.Add(product);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка получения товаров: {ex.Message}");
                // Резервный вариант через прямой запрос
                return GetAllProductsDirect(includeUnavailable);
            }

            return products;
        }

        // Альтернативный метод через прямой запрос
        private List<Product> GetAllProductsDirect(bool includeUnavailable = false)
        {
            var products = new List<Product>();

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string sql = @"
                        SELECT 
                            p.Id,
                            p.SKU,
                            p.Name,
                            p.CategoryId,
                            ISNULL(c.Name, 'Без категории') as CategoryName,
                            ISNULL(p.Description, '') as Description,
                            p.Price,
                            p.CostPrice,
                            p.Stock,
                            p.MinStockLevel,
                            ISNULL(p.Size, '') as Size,
                            ISNULL(p.Color, '') as Color,
                            ISNULL(p.Brand, '') as Brand,
                            ISNULL(p.Material, '') as Material,
                            ISNULL(p.Gender, '') as Gender,
                            p.IsAvailable,
                            p.IsNew,
                            p.Discount,
                            p.Rating,
                            p.CreatedDate,
                            p.UpdatedDate
                        FROM Products p
                        LEFT JOIN Categories c ON p.CategoryId = c.Id
                        WHERE (@IncludeUnavailable = 1 OR p.IsAvailable = 1)
                        ORDER BY p.Name";

                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@IncludeUnavailable", includeUnavailable);

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var product = new Product
                                {
                                    Id = reader.GetInt32(reader.GetOrdinal("Id")),
                                    SKU = reader.GetString(reader.GetOrdinal("SKU")),
                                    Name = reader.GetString(reader.GetOrdinal("Name")),
                                    CategoryId = reader["CategoryId"] != DBNull.Value ? reader.GetInt32(reader.GetOrdinal("CategoryId")) : (int?)null,
                                    Category = reader.GetString(reader.GetOrdinal("CategoryName")),
                                    Description = reader.GetString(reader.GetOrdinal("Description")),
                                    Price = reader.GetDecimal(reader.GetOrdinal("Price")),
                                    CostPrice = reader["CostPrice"] != DBNull.Value ? reader.GetDecimal(reader.GetOrdinal("CostPrice")) : (decimal?)null,
                                    Stock = reader.GetInt32(reader.GetOrdinal("Stock")),
                                    MinStockLevel = reader["MinStockLevel"] != DBNull.Value ? reader.GetInt32(reader.GetOrdinal("MinStockLevel")) : (int?)null,
                                    Size = reader.GetString(reader.GetOrdinal("Size")),
                                    Color = reader.GetString(reader.GetOrdinal("Color")),
                                    Brand = reader.GetString(reader.GetOrdinal("Brand")),
                                    Material = reader.GetString(reader.GetOrdinal("Material")),
                                    Gender = reader.GetString(reader.GetOrdinal("Gender")),
                                    IsAvailable = reader.GetBoolean(reader.GetOrdinal("IsAvailable")),
                                    IsNew = reader.GetBoolean(reader.GetOrdinal("IsNew")),
                                    Discount = reader["Discount"] != DBNull.Value ? reader.GetDecimal(reader.GetOrdinal("Discount")) : (decimal?)null,
                                    Rating = reader["Rating"] != DBNull.Value ? reader.GetDecimal(reader.GetOrdinal("Rating")) : (decimal?)null,
                                    CreatedDate = reader.GetDateTime(reader.GetOrdinal("CreatedDate")),
                                    UpdatedDate = reader["UpdatedDate"] != DBNull.Value ? reader.GetDateTime(reader.GetOrdinal("UpdatedDate")) : (DateTime?)null
                                };

                                product.UpdateStockStatus();
                                products.Add(product);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка в GetAllProductsDirect: {ex.Message}");
            }

            return products;
        }

        // Получить товар по ID (исправленная версия)
        public Product GetProductById(int id)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    using (var command = new SqlCommand("GetProductById", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;
                        command.Parameters.AddWithValue("@ProductId", id);

                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                var product = new Product
                                {
                                    Id = reader.GetInt32(reader.GetOrdinal("Id")),
                                    SKU = reader.GetString(reader.GetOrdinal("SKU")),
                                    Name = reader.GetString(reader.GetOrdinal("Name")),
                                    CategoryId = reader["CategoryId"] != DBNull.Value ? reader.GetInt32(reader.GetOrdinal("CategoryId")) : (int?)null,
                                    Category = reader["CategoryName"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("CategoryName")) : "Без категории",
                                    Description = reader["Description"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("Description")) : "",
                                    Price = reader.GetDecimal(reader.GetOrdinal("Price")),
                                    CostPrice = reader["CostPrice"] != DBNull.Value ? reader.GetDecimal(reader.GetOrdinal("CostPrice")) : (decimal?)null,
                                    Stock = reader.GetInt32(reader.GetOrdinal("Stock")),
                                    MinStockLevel = reader["MinStockLevel"] != DBNull.Value ? reader.GetInt32(reader.GetOrdinal("MinStockLevel")) : (int?)null,
                                    Size = reader["Size"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("Size")) : "",
                                    Color = reader["Color"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("Color")) : "",
                                    Brand = reader["Brand"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("Brand")) : "",
                                    Material = reader["Material"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("Material")) : "",
                                    Gender = reader["Gender"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("Gender")) : "",
                                    IsAvailable = reader.GetBoolean(reader.GetOrdinal("IsAvailable")),
                                    IsNew = reader.GetBoolean(reader.GetOrdinal("IsNew")),
                                    Discount = reader["Discount"] != DBNull.Value ? reader.GetDecimal(reader.GetOrdinal("Discount")) : (decimal?)null,
                                    Rating = reader["Rating"] != DBNull.Value ? reader.GetDecimal(reader.GetOrdinal("Rating")) : (decimal?)null,
                                    CreatedDate = reader.GetDateTime(reader.GetOrdinal("CreatedDate")),
                                    UpdatedDate = reader["UpdatedDate"] != DBNull.Value ? reader.GetDateTime(reader.GetOrdinal("UpdatedDate")) : (DateTime?)null
                                };

                                product.UpdateStockStatus();
                                return product;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка получения товара: {ex.Message}");
            }

            return null;
        }

        // Добавить товар (исправленная версия)
        public int AddProduct(Product product)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    // Генерируем SKU если пустой
                    if (string.IsNullOrWhiteSpace(product.SKU))
                    {
                        product.SKU = GenerateNewSKU(connection);
                    }

                    // Проверяем уникальность SKU
                    if (SkuExists(product.SKU, connection))
                    {
                        throw new Exception($"Товар с артикулом '{product.SKU}' уже существует!");
                    }

                    // Получаем CategoryId из названия категории
                    int? categoryId = null;
                    if (!string.IsNullOrEmpty(product.Category) && product.Category != "Без категории")
                    {
                        categoryId = GetOrCreateCategory(product.Category, connection);
                    }

                    // SQL-запрос для вставки данных
                    string sql = @"
        INSERT INTO Products (SKU, Name, CategoryId, Description, Price, CostPrice, Stock, MinStockLevel, Size, Color, Brand, Material, Gender, IsAvailable, IsNew, Discount, Rating)
        OUTPUT INSERTED.Id
        VALUES (@SKU, @Name, @CategoryId, @Description, @Price, @CostPrice, @Stock, @MinStockLevel, @Size, @Color, @Brand, @Material, @Gender, @IsAvailable, @IsNew, @Discount, @Rating)";

                    using (var command = new SqlCommand(sql, connection))
                    {
                        // Добавление параметров
                        command.Parameters.AddWithValue("@SKU", product.SKU);
                        command.Parameters.AddWithValue("@Name", product.Name);
                        command.Parameters.AddWithValue("@CategoryId", categoryId.HasValue ? (object)categoryId.Value : DBNull.Value);
                        command.Parameters.AddWithValue("@Description", string.IsNullOrEmpty(product.Description) ? DBNull.Value : (object)product.Description);
                        command.Parameters.AddWithValue("@Price", product.Price);
                        command.Parameters.AddWithValue("@CostPrice", product.CostPrice.HasValue ? (object)product.CostPrice.Value : DBNull.Value);
                        command.Parameters.AddWithValue("@Stock", product.Stock);
                        command.Parameters.AddWithValue("@MinStockLevel", product.MinStockLevel ?? 5);
                        command.Parameters.AddWithValue("@Size", string.IsNullOrEmpty(product.Size) ? DBNull.Value : (object)product.Size);
                        command.Parameters.AddWithValue("@Color", string.IsNullOrEmpty(product.Color) ? DBNull.Value : (object)product.Color);
                        command.Parameters.AddWithValue("@Brand", string.IsNullOrEmpty(product.Brand) ? DBNull.Value : (object)product.Brand);
                        command.Parameters.AddWithValue("@Material", string.IsNullOrEmpty(product.Material) ? DBNull.Value : (object)product.Material);
                        command.Parameters.AddWithValue("@Gender", string.IsNullOrEmpty(product.Gender) ? DBNull.Value : (object)product.Gender);
                        command.Parameters.AddWithValue("@IsAvailable", product.IsAvailable);
                        command.Parameters.AddWithValue("@IsNew", product.IsNew);
                        command.Parameters.AddWithValue("@Discount", product.Discount.HasValue ? (object)product.Discount.Value : DBNull.Value);
                        command.Parameters.AddWithValue("@Rating", product.Rating.HasValue ? (object)product.Rating.Value : DBNull.Value);

                        // Выполнение команды и получение ID вставленной записи
                        var insertedProductId = (int)command.ExecuteScalar();

                        return insertedProductId; // Возвращаем ID вставленного товара
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка добавления товара: {ex.Message}");
                throw new Exception($"Ошибка добавления товара: {ex.Message}");
            }

            return 0;
        }

        // Обновить товар (исправленная версия)
        public bool UpdateProduct(Product product)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    // Получаем CategoryId из названия категории
                    int? categoryId = null;
                    if (!string.IsNullOrEmpty(product.Category) && product.Category != "Без категории")
                    {
                        categoryId = GetOrCreateCategory(product.Category, connection);
                    }

                    // SQL-запрос для обновления данных
                    string sql = @"
            UPDATE Products
            SET 
                Name = @Name,
                CategoryId = @CategoryId,
                Description = @Description,
                Price = @Price,
                CostPrice = @CostPrice,
                Stock = @Stock,
                MinStockLevel = @MinStockLevel,
                Size = @Size,
                Color = @Color,
                Brand = @Brand,
                Material = @Material,
                Gender = @Gender,
                IsAvailable = @IsAvailable,
                IsNew = @IsNew,
                Discount = @Discount,
                Rating = @Rating
            WHERE Id = @Id";

                    using (var command = new SqlCommand(sql, connection))
                    {
                        // Добавление параметров
                        command.Parameters.AddWithValue("@Id", product.Id);
                        command.Parameters.AddWithValue("@Name", product.Name);
                        command.Parameters.AddWithValue("@CategoryId", categoryId.HasValue ? (object)categoryId.Value : DBNull.Value);
                        command.Parameters.AddWithValue("@Description", string.IsNullOrEmpty(product.Description) ? DBNull.Value : (object)product.Description);
                        command.Parameters.AddWithValue("@Price", product.Price);
                        command.Parameters.AddWithValue("@CostPrice", product.CostPrice.HasValue ? (object)product.CostPrice.Value : DBNull.Value);
                        command.Parameters.AddWithValue("@Stock", product.Stock);
                        command.Parameters.AddWithValue("@MinStockLevel", product.MinStockLevel ?? 5);
                        command.Parameters.AddWithValue("@Size", string.IsNullOrEmpty(product.Size) ? DBNull.Value : (object)product.Size);
                        command.Parameters.AddWithValue("@Color", string.IsNullOrEmpty(product.Color) ? DBNull.Value : (object)product.Color);
                        command.Parameters.AddWithValue("@Brand", string.IsNullOrEmpty(product.Brand) ? DBNull.Value : (object)product.Brand);
                        command.Parameters.AddWithValue("@Material", string.IsNullOrEmpty(product.Material) ? DBNull.Value : (object)product.Material);
                        command.Parameters.AddWithValue("@Gender", string.IsNullOrEmpty(product.Gender) ? DBNull.Value : (object)product.Gender);
                        command.Parameters.AddWithValue("@IsAvailable", product.IsAvailable);
                        command.Parameters.AddWithValue("@IsNew", product.IsNew);
                        command.Parameters.AddWithValue("@Discount", product.Discount.HasValue ? (object)product.Discount.Value : DBNull.Value);
                        command.Parameters.AddWithValue("@Rating", product.Rating.HasValue ? (object)product.Rating.Value : DBNull.Value);

                        // Выполнение команды и получение количества затронутых строк
                        int rowsAffected = command.ExecuteNonQuery();

                        return rowsAffected > 0; // Возвращаем true, если обновление прошло успешно
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка обновления товара: {ex.Message}");
                throw new Exception($"Ошибка обновления товара: {ex.Message}");
            }

            return false;
        }

        // Удалить товар (исправленная версия)
        public bool DeleteProduct(int id, bool forceDelete = false)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    // SQL-запрос для удаления товара
                    string sql = "DELETE FROM Products WHERE Id = @Id";

                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@Id", id);
                        int rowsAffected = command.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка удаления товара: {ex.Message}");
                throw new Exception($"Ошибка удаления товара: {ex.Message}");
            }

            return false;
        }

        // Получить категории
        public List<string> GetAllCategories()
        {
            var categories = new List<string>();

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string sql = @"
                        SELECT Name 
                        FROM Categories 
                        WHERE IsActive = 1
                        ORDER BY SortOrder, Name";

                    using (var command = new SqlCommand(sql, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            categories.Add(reader.GetString(0));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка получения категорий: {ex.Message}");
                // Резервный список категорий
                categories = new List<string>
                {
                    "Мужская одежда", "Женская одежда", "Детская одежда",
                    "Верхняя одежда", "Аксессуары", "Обувь"
                };
            }

            return categories;
        }

        // Получить или создать категорию
        private int GetOrCreateCategory(string categoryName, SqlConnection connection)
        {
            // Ищем существующую категорию
            string findSql = @"
                SELECT Id 
                FROM Categories 
                WHERE Name = @Name 
                  AND IsActive = 1";

            using (var findCmd = new SqlCommand(findSql, connection))
            {
                findCmd.Parameters.AddWithValue("@Name", categoryName);
                var result = findCmd.ExecuteScalar();

                if (result != null && result != DBNull.Value)
                {
                    return Convert.ToInt32(result);
                }
            }

            // Создаем новую категорию
            string insertSql = @"
                INSERT INTO Categories (Name, Description, IsActive, SortOrder, CreatedDate) 
                VALUES (@Name, '', 1, 99, GETDATE());
                SELECT SCOPE_IDENTITY();";

            using (var insertCmd = new SqlCommand(insertSql, connection))
            {
                insertCmd.Parameters.AddWithValue("@Name", categoryName);
                var newId = insertCmd.ExecuteScalar();
                return Convert.ToInt32(newId);
            }
        }

        // Проверить существование SKU
        private bool SkuExists(string sku, SqlConnection connection)
        {
            string sql = "SELECT COUNT(*) FROM Products WHERE SKU = @SKU";
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddWithValue("@SKU", sku);
                int count = (int)command.ExecuteScalar();
                return count > 0;
            }
        }

        // Сгенерировать новый SKU
        private string GenerateNewSKU(SqlConnection connection)
        {
            string baseSku = "PROD" + DateTime.Now.ToString("yyyyMMdd");
            int counter = 1;
            string sku = baseSku;

            while (SkuExists(sku, connection))
            {
                sku = $"{baseSku}-{counter:000}";
                counter++;

                if (counter > 999)
                {
                    throw new Exception("Не удалось сгенерировать уникальный SKU");
                }
            }

            return sku;
        }

        // Публичная версия генерации SKU
        public string GenerateNewSKU()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    return GenerateNewSKU(connection);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при генерации SKU: {ex.Message}");
                return "PROD" + DateTime.Now.ToString("yyyyMMddHHmmss");
            }
        }

        // Получить статистику по товарам
        public Dictionary<string, object> GetProductsStatistics()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string sql = @"
                        SELECT 
                            COUNT(*) as TotalProducts,
                            SUM(Stock) as TotalStock,
                            AVG(Price) as AvgPrice,
                            MIN(Price) as MinPrice,
                            MAX(Price) as MaxPrice,
                            SUM(Price * Stock) as TotalValue
                        FROM Products 
                        WHERE IsAvailable = 1";

                    using (var command = new SqlCommand(sql, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            var stats = new Dictionary<string, object>
                            {
                                ["TotalProducts"] = reader["TotalProducts"] != DBNull.Value ? Convert.ToInt32(reader["TotalProducts"]) : 0,
                                ["TotalStock"] = reader["TotalStock"] != DBNull.Value ? Convert.ToInt32(reader["TotalStock"]) : 0,
                                ["AvgPrice"] = reader["AvgPrice"] != DBNull.Value ? Math.Round(Convert.ToDecimal(reader["AvgPrice"]), 2) : 0,
                                ["MinPrice"] = reader["MinPrice"] != DBNull.Value ? Convert.ToDecimal(reader["MinPrice"]) : 0,
                                ["MaxPrice"] = reader["MaxPrice"] != DBNull.Value ? Convert.ToDecimal(reader["MaxPrice"]) : 0,
                                ["TotalValue"] = reader["TotalValue"] != DBNull.Value ? Math.Round(Convert.ToDecimal(reader["TotalValue"]), 2) : 0
                            };

                            return stats;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка получения статистики: {ex.Message}");
            }

            return new Dictionary<string, object>();
        }

        // Получить товары с низким запасом
        public List<Product> GetLowStockProducts(int threshold = 5)
        {
            var products = new List<Product>();

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string sql = @"
                        SELECT 
                            p.Id,
                            p.Name,
                            p.SKU,
                            ISNULL(c.Name, 'Без категории') as CategoryName,
                            p.Price,
                            p.Stock,
                            p.MinStockLevel
                        FROM Products p
                        LEFT JOIN Categories c ON p.CategoryId = c.Id
                        WHERE p.Stock > 0 
                          AND p.Stock <= @Threshold
                          AND p.IsAvailable = 1
                        ORDER BY p.Stock, p.Name";

                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@Threshold", threshold);

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var product = new Product
                                {
                                    Id = reader.GetInt32(reader.GetOrdinal("Id")),
                                    Name = reader.GetString(reader.GetOrdinal("Name")),
                                    SKU = reader.GetString(reader.GetOrdinal("SKU")),
                                    Category = reader.GetString(reader.GetOrdinal("CategoryName")),
                                    Price = reader.GetDecimal(reader.GetOrdinal("Price")),
                                    Stock = reader.GetInt32(reader.GetOrdinal("Stock")),
                                    MinStockLevel = reader["MinStockLevel"] != DBNull.Value ? reader.GetInt32(reader.GetOrdinal("MinStockLevel")) : (int?)null
                                };

                                product.UpdateStockStatus();
                                products.Add(product);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка получения товаров с низким запасом: {ex.Message}");
            }

            return products;
        }

        // Получить товары с нулевым запасом
        public List<Product> GetOutOfStockProducts()
        {
            var products = new List<Product>();

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string sql = @"
                        SELECT 
                            p.Id,
                            p.Name,
                            p.SKU,
                            ISNULL(c.Name, 'Без категории') as CategoryName,
                            p.Price,
                            p.Stock
                        FROM Products p
                        LEFT JOIN Categories c ON p.CategoryId = c.Id
                        WHERE p.Stock = 0
                          AND p.IsAvailable = 1
                        ORDER BY p.Name";

                    using (var command = new SqlCommand(sql, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var product = new Product
                            {
                                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                                Name = reader.GetString(reader.GetOrdinal("Name")),
                                SKU = reader.GetString(reader.GetOrdinal("SKU")),
                                Category = reader.GetString(reader.GetOrdinal("CategoryName")),
                                Price = reader.GetDecimal(reader.GetOrdinal("Price")),
                                Stock = reader.GetInt32(reader.GetOrdinal("Stock"))
                            };

                            product.UpdateStockStatus();
                            products.Add(product);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка получения товаров с нулевым запасом: {ex.Message}");
            }

            return products;
        }

        // Тест подключения к базе данных
        public string TestDatabase()
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string result = $"✅ Подключено к базе: {connection.Database}\n";

                    // Проверяем таблицы
                    using (var cmd = new SqlCommand(
                        "SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE' ORDER BY TABLE_NAME",
                        connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        result += "\nТаблицы в базе:\n";
                        while (reader.Read())
                        {
                            result += $"  - {reader["TABLE_NAME"]}\n";
                        }
                    }

                    // Проверяем таблицу Products
                    using (var cmd = new SqlCommand("SELECT COUNT(*) FROM Products", connection))
                    {
                        int count = (int)cmd.ExecuteScalar();
                        result += $"\nТоваров в таблице Products: {count}\n";
                    }

                    // Проверяем таблицу Users
                    using (var cmd = new SqlCommand("SELECT COUNT(*) FROM Users", connection))
                    {
                        int count = (int)cmd.ExecuteScalar();
                        result += $"Пользователей в таблице Users: {count}\n";
                    }

                    // Проверяем таблицу Orders
                    using (var cmd = new SqlCommand("SELECT COUNT(*) FROM Orders", connection))
                    {
                        int count = (int)cmd.ExecuteScalar();
                        result += $"Заказов в таблице Orders: {count}\n";
                    }

                    return result;
                }
            }
            catch (Exception ex)
            {
                return $"❌ Ошибка подключения: {ex.Message}\nСтрока подключения: {_connectionString}";
            }
        }

        // Получить товары по категории
        public List<Product> GetProductsByCategory(string categoryName)
        {
            var products = new List<Product>();

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    using (var command = new SqlCommand("GetProductsByCategory", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;
                        command.Parameters.AddWithValue("@CategoryName", categoryName);

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var product = new Product
                                {
                                    Id = reader.GetInt32(reader.GetOrdinal("Id")),
                                    SKU = reader.GetString(reader.GetOrdinal("SKU")),
                                    Name = reader.GetString(reader.GetOrdinal("Name")),
                                    CategoryId = reader["CategoryId"] != DBNull.Value ? reader.GetInt32(reader.GetOrdinal("CategoryId")) : (int?)null,
                                    Category = reader["CategoryName"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("CategoryName")) : "Без категории",
                                    Description = reader["Description"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("Description")) : "",
                                    Price = reader.GetDecimal(reader.GetOrdinal("Price")),
                                    Stock = reader.GetInt32(reader.GetOrdinal("Stock")),
                                    Size = reader["Size"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("Size")) : "",
                                    Color = reader["Color"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("Color")) : "",
                                    Brand = reader["Brand"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("Brand")) : "",
                                    Material = reader["Material"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("Material")) : "",
                                    Gender = reader["Gender"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("Gender")) : "",
                                    IsAvailable = reader.GetBoolean(reader.GetOrdinal("IsAvailable")),
                                    IsNew = reader.GetBoolean(reader.GetOrdinal("IsNew")),
                                    Discount = reader["Discount"] != DBNull.Value ? reader.GetDecimal(reader.GetOrdinal("Discount")) : (decimal?)null,
                                    Rating = reader["Rating"] != DBNull.Value ? reader.GetDecimal(reader.GetOrdinal("Rating")) : (decimal?)null,
                                    CreatedDate = reader.GetDateTime(reader.GetOrdinal("CreatedDate"))
                                };

                                product.UpdateStockStatus();
                                products.Add(product);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка получения товаров по категории: {ex.Message}");
            }

            return products;
        }

        // Поиск товаров
        public List<Product> SearchProducts(string searchText)
        {
            var products = new List<Product>();

            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    connection.Open();

                    string sql = @"
                        SELECT 
                            p.Id,
                            p.SKU,
                            p.Name,
                            p.CategoryId,
                            ISNULL(c.Name, 'Без категории') as CategoryName,
                            ISNULL(p.Description, '') as Description,
                            p.Price,
                            p.Stock,
                            p.Size,
                            p.Color,
                            p.Brand,
                            p.Material,
                            p.Gender,
                            p.IsAvailable,
                            p.IsNew,
                            p.Discount,
                            p.Rating,
                            p.CreatedDate
                        FROM Products p
                        LEFT JOIN Categories c ON p.CategoryId = c.Id
                        WHERE p.IsAvailable = 1
                          AND (
                            p.Name LIKE @SearchText OR
                            p.SKU LIKE @SearchText OR
                            p.Brand LIKE @SearchText OR
                            p.Description LIKE @SearchText OR
                            c.Name LIKE @SearchText
                          )
                        ORDER BY p.Name";

                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@SearchText", "%" + searchText + "%");

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var product = new Product
                                {
                                    Id = reader.GetInt32(reader.GetOrdinal("Id")),
                                    SKU = reader.GetString(reader.GetOrdinal("SKU")),
                                    Name = reader.GetString(reader.GetOrdinal("Name")),
                                    CategoryId = reader["CategoryId"] != DBNull.Value ? reader.GetInt32(reader.GetOrdinal("CategoryId")) : (int?)null,
                                    Category = reader.GetString(reader.GetOrdinal("CategoryName")),
                                    Description = reader.GetString(reader.GetOrdinal("Description")),
                                    Price = reader.GetDecimal(reader.GetOrdinal("Price")),
                                    Stock = reader.GetInt32(reader.GetOrdinal("Stock")),
                                    Size = reader.GetString(reader.GetOrdinal("Size")),
                                    Color = reader.GetString(reader.GetOrdinal("Color")),
                                    Brand = reader.GetString(reader.GetOrdinal("Brand")),
                                    Material = reader.GetString(reader.GetOrdinal("Material")),
                                    Gender = reader.GetString(reader.GetOrdinal("Gender")),
                                    IsAvailable = reader.GetBoolean(reader.GetOrdinal("IsAvailable")),
                                    IsNew = reader.GetBoolean(reader.GetOrdinal("IsNew")),
                                    Discount = reader["Discount"] != DBNull.Value ? reader.GetDecimal(reader.GetOrdinal("Discount")) : (decimal?)null,
                                    Rating = reader["Rating"] != DBNull.Value ? reader.GetDecimal(reader.GetOrdinal("Rating")) : (decimal?)null,
                                    CreatedDate = reader.GetDateTime(reader.GetOrdinal("CreatedDate"))
                                };

                                product.UpdateStockStatus();
                                products.Add(product);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка поиска товаров: {ex.Message}");
            }

            return products;
        }
    }
}
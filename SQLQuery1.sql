-- ============================================
-- СОЗДАНИЕ БАЗЫ ДАННЫХ "МАГАЗИН ОДЕЖДЫ"
-- ============================================

-- Создаем базу, если она не существует
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'ClothingStoreDB')
BEGIN
    CREATE DATABASE ClothingStoreDB;
    PRINT '✅ База ClothingStoreDB создана';
END
ELSE
BEGIN
    PRINT '✅ База ClothingStoreDB уже существует';
END
GO

USE ClothingStoreDB;
GO

-- ============================================
-- СОЗДАЕМ ОСНОВНЫЕ ТАБЛИЦЫ (если их нет)
-- ============================================

-- Таблица Users (БЕЗ Phone, LastLogin и Address)
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Users')
BEGIN
    PRINT 'Создаем таблицу Users...';
    
    CREATE TABLE Users (
        Id INT PRIMARY KEY IDENTITY(1,1),
        Username NVARCHAR(50) NOT NULL UNIQUE,
        Password NVARCHAR(100) NOT NULL,
        FullName NVARCHAR(100) NULL,
        Role NVARCHAR(20) NOT NULL 
            CHECK (Role IN ('Admin', 'Seller', 'Client')),
        IsActive BIT NOT NULL DEFAULT 1,
        CreatedDate DATETIME NOT NULL DEFAULT GETDATE(),
        Email NVARCHAR(100) NULL
    );
    
    CREATE INDEX IX_User_Username ON Users(Username);
    PRINT '✅ Таблица Users создана';
END
ELSE
BEGIN
  
    IF EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Users' AND COLUMN_NAME = 'Phone')
    BEGIN
        ALTER TABLE Users DROP COLUMN Phone;
        PRINT 'Удалено поле Phone из таблицы Users';
    END
    
    IF EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Users' AND COLUMN_NAME = 'LastLogin')
    BEGIN
        ALTER TABLE Users DROP COLUMN LastLogin;
        PRINT 'Удалено поле LastLogin из таблицы Users';
    END
    

    IF EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Users' AND COLUMN_NAME = 'Address')
    BEGIN
        ALTER TABLE Users DROP COLUMN Address;
        PRINT 'Удалено поле Address из таблицы Users';
    END
    
    PRINT '✅ Таблица Users уже существует';
END
GO

-- Таблица Categories
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Categories')
BEGIN
    PRINT 'Создаем таблицу Categories...';
    
    CREATE TABLE Categories (
        Id INT PRIMARY KEY IDENTITY(1,1),
        Name NVARCHAR(100) NOT NULL UNIQUE,
        Description NVARCHAR(500) NULL,
        IsActive BIT NOT NULL DEFAULT 1,
        CreatedDate DATETIME NOT NULL DEFAULT GETDATE(),
        SortOrder INT NOT NULL DEFAULT 0
    );
    PRINT '✅ Таблица Categories создана';
END
ELSE
BEGIN
    PRINT '✅ Таблица Categories уже существует';
END
GO

-- Таблица Products
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Products')
BEGIN
    PRINT 'Создаем таблицу Products...';
    
    CREATE TABLE Products (
        Id INT PRIMARY KEY IDENTITY(1,1),
        SKU NVARCHAR(50) NOT NULL UNIQUE,
        Name NVARCHAR(200) NOT NULL,
        CategoryId INT NULL,
        Description NVARCHAR(MAX) NULL,
        Price DECIMAL(10,2) NOT NULL CHECK (Price >= 0),
        CostPrice DECIMAL(10,2) NULL,
        Stock INT NOT NULL DEFAULT 0 CHECK (Stock >= 0),
        MinStockLevel INT NOT NULL DEFAULT 5,
        Size NVARCHAR(20) NULL,
        Color NVARCHAR(50) NULL,
        Brand NVARCHAR(100) NULL,
        Material NVARCHAR(100) NULL,
        Gender NVARCHAR(10) NULL,
        IsAvailable BIT NOT NULL DEFAULT 1,
        CreatedDate DATETIME NOT NULL DEFAULT GETDATE(),
        UpdatedDate DATETIME NULL,
        IsNew BIT NOT NULL DEFAULT 1,
        Discount DECIMAL(5,2) NULL,
        Rating DECIMAL(3,2) NULL,
        
        CONSTRAINT FK_Products_Categories 
            FOREIGN KEY (CategoryId) 
            REFERENCES Categories(Id)
    );
    
    CREATE INDEX IX_Products_Category ON Products(CategoryId);
    CREATE INDEX IX_Products_SKU ON Products(SKU);
    CREATE INDEX IX_Products_Price ON Products(Price);
    CREATE INDEX IX_Products_Stock ON Products(Stock) WHERE Stock > 0;
    CREATE INDEX IX_Products_IsAvailable ON Products(IsAvailable);
    PRINT '✅ Таблица Products создана';
END
ELSE
BEGIN
    PRINT '✅ Таблица Products уже существует';
END
GO

-- Таблица Shifts
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Shifts')
BEGIN
    PRINT 'Создаем таблицу Shifts...';
    
    CREATE TABLE Shifts (
        Id INT PRIMARY KEY IDENTITY(1,1),
        SellerId INT NOT NULL,
        ShiftNumber INT NOT NULL DEFAULT 1,
        StartTime DATETIME NOT NULL DEFAULT GETDATE(),
        EndTime DATETIME NULL,
        InitialCash DECIMAL(18,2) NOT NULL DEFAULT 0,
        TotalSales DECIMAL(18,2) NOT NULL DEFAULT 0,
        TotalOrders INT NOT NULL DEFAULT 0,
        Status NVARCHAR(20) NOT NULL DEFAULT 'Active'
            CHECK (Status IN ('Active', 'Closed')),
        
        CONSTRAINT FK_Shifts_Users 
            FOREIGN KEY (SellerId) 
            REFERENCES Users(Id)
    );
    
    CREATE INDEX IX_Shifts_Seller ON Shifts(SellerId);
    CREATE INDEX IX_Shifts_Status ON Shifts(Status);
    PRINT '✅ Таблица Shifts создана';
END
ELSE
BEGIN
    PRINT '✅ Таблица Shifts уже существует';
END
GO

-- Таблица Orders
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Orders')
BEGIN
    PRINT 'Создаем таблицу Orders...';
    
    CREATE TABLE Orders (
        Id INT PRIMARY KEY IDENTITY(1,1),
        OrderNumber NVARCHAR(50) NOT NULL UNIQUE,
        UserId INT NULL,
        SellerId INT NOT NULL,
        ShiftId INT NULL,
        OrderDate DATETIME NOT NULL DEFAULT GETDATE(),
        Status NVARCHAR(50) NOT NULL DEFAULT 'Delivered'
            CHECK (Status IN ('Pending', 'Processing', 'Shipped', 'Delivered', 'Cancelled', 'Reserved')),
        TotalAmount DECIMAL(18,2) NOT NULL DEFAULT 0,
        PaymentMethod NVARCHAR(50) NULL,
        PaymentStatus NVARCHAR(50) NOT NULL DEFAULT 'Paid'
            CHECK (PaymentStatus IN ('Unpaid', 'Paid', 'PartiallyPaid')),
        CustomerName NVARCHAR(200) NULL,
        
        CONSTRAINT FK_Orders_User
            FOREIGN KEY (UserId) 
            REFERENCES Users(Id),
            
        CONSTRAINT FK_Orders_Seller 
            FOREIGN KEY (SellerId) 
            REFERENCES Users(Id),
            
        CONSTRAINT FK_Orders_Shifts 
            FOREIGN KEY (ShiftId) 
            REFERENCES Shifts(Id)
    );
    
    CREATE INDEX IX_Orders_User ON Orders(UserId);
    CREATE INDEX IX_Orders_Seller ON Orders(SellerId);
    CREATE INDEX IX_Orders_OrderDate ON Orders(OrderDate DESC);
    PRINT '✅ Таблица Orders создана';
END
ELSE
BEGIN
    PRINT '✅ Таблица Orders уже существует';
END
GO

-- Таблица OrderDetails
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'OrderDetails')
BEGIN
    PRINT 'Создаем таблицу OrderDetails...';
    
    CREATE TABLE OrderDetails (
        Id INT PRIMARY KEY IDENTITY(1,1),
        OrderId INT NOT NULL,
        ProductId INT NOT NULL,
        Quantity INT NOT NULL CHECK (Quantity > 0),
        UnitPrice DECIMAL(10,2) NOT NULL,
        TotalPrice DECIMAL(18,2) NOT NULL,
        Size NVARCHAR(20) NULL,
        Color NVARCHAR(50) NULL,
        ProductName NVARCHAR(200) NULL,
        
        CONSTRAINT FK_OrderDetails_Orders 
            FOREIGN KEY (OrderId) 
            REFERENCES Orders(Id) 
            ON DELETE CASCADE,
            
        CONSTRAINT FK_OrderDetails_Products 
            FOREIGN KEY (ProductId) 
            REFERENCES Products(Id)
    );
    
    CREATE INDEX IX_OrderDetails_Order ON OrderDetails(OrderId);
    CREATE INDEX IX_OrderDetails_Product ON OrderDetails(ProductId);
    PRINT '✅ Таблица OrderDetails создана';
END
ELSE
BEGIN
    PRINT '✅ Таблица OrderDetails уже существует';
END
GO

-- Таблица Cart
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Cart')
BEGIN
    PRINT 'Создаем таблицу Cart...';
    
    CREATE TABLE Cart (
        Id INT PRIMARY KEY IDENTITY(1,1),
        UserId INT NOT NULL,
        ProductId INT NOT NULL,
        Quantity INT NOT NULL DEFAULT 1 CHECK (Quantity > 0),
        AddedDate DATETIME NOT NULL DEFAULT GETDATE(),
        UpdatedDate DATETIME NULL,
        Size NVARCHAR(20) NULL,
        Color NVARCHAR(50) NULL,
        Notes NVARCHAR(500) NULL,
        
        CONSTRAINT FK_Cart_Users 
            FOREIGN KEY (UserId) 
            REFERENCES Users(Id)
            ON DELETE CASCADE,
            
        CONSTRAINT FK_Cart_Products 
            FOREIGN KEY (ProductId) 
            REFERENCES Products(Id)
            ON DELETE CASCADE,
            
        CONSTRAINT UQ_Cart_User_Product 
            UNIQUE (UserId, ProductId)
    );
    
    CREATE INDEX IX_Cart_User ON Cart(UserId);
    CREATE INDEX IX_Cart_Product ON Cart(ProductId);
    PRINT '✅ Таблица Cart создана';
END
ELSE
BEGIN
    PRINT '✅ Таблица Cart уже существует';
END
GO

-- Таблица Reservations
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Reservations')
BEGIN
    PRINT 'Создаем таблицу Reservations...';
    
    CREATE TABLE Reservations (
        Id INT PRIMARY KEY IDENTITY(1,1),
        ProductId INT NOT NULL,
        UserId INT NOT NULL,
        Quantity INT NOT NULL DEFAULT 1,
        ReservedUntil DATETIME NOT NULL,
        Status NVARCHAR(20) NOT NULL DEFAULT 'Active'
            CHECK (Status IN ('Active', 'Completed', 'Cancelled', 'Expired')),
        CreatedDate DATETIME NOT NULL DEFAULT GETDATE(),
        
        CONSTRAINT FK_Reservations_Product 
            FOREIGN KEY (ProductId) 
            REFERENCES Products(Id),
            
        CONSTRAINT FK_Reservations_User 
            FOREIGN KEY (UserId) 
            REFERENCES Users(Id)
    );
    
    CREATE INDEX IX_Reservations_Product ON Reservations(ProductId);
    CREATE INDEX IX_Reservations_User ON Reservations(UserId);
    CREATE INDEX IX_Reservations_Status ON Reservations(Status);
    PRINT '✅ Таблица Reservations создана';
END
ELSE
BEGIN
    PRINT '✅ Таблица Reservations уже существует';
END
GO

-- ============================================
-- СОЗДАЕМ ТИП ДЛЯ ПЕРЕДАЧИ ТОВАРОВ В ЗАКАЗ
-- ============================================

IF TYPE_ID('OrderItemType') IS NOT NULL 
    DROP TYPE OrderItemType;
GO

CREATE TYPE OrderItemType AS TABLE
(
    ProductId INT,
    Quantity INT,
    Size NVARCHAR(20) NULL,
    Color NVARCHAR(50) NULL
);
GO
PRINT '✅ Тип OrderItemType создан';
GO

-- ============================================
-- СОЗДАЕМ ХРАНИМЫЕ ПРОЦЕДУРЫ
-- ============================================

-- Процедура CheckLogin (обновленная - без Address)
IF OBJECT_ID('CheckLogin', 'P') IS NOT NULL 
    DROP PROCEDURE CheckLogin;
GO

CREATE PROCEDURE CheckLogin
    @Username NVARCHAR(50),
    @Password NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @UserId INT;
    DECLARE @StoredPassword NVARCHAR(100);
    
    SELECT 
        @UserId = Id,
        @StoredPassword = Password
    FROM Users 
    WHERE Username = @Username 
      AND IsActive = 1;
    
    IF @UserId IS NOT NULL AND @StoredPassword = @Password
    BEGIN
        -- Возвращаем данные пользователя, включая пароль
        SELECT 
            Id,
            Username,
            Password,
            FullName,
            Role,
            IsActive,
            CreatedDate,
            Email
        FROM Users
        WHERE Id = @UserId;
    END
    ELSE
    BEGIN
        SELECT TOP 0 * FROM Users;
    END
END;
GO
PRINT '✅ Процедура CheckLogin создана';
GO

-- Процедура GetAllProducts
IF OBJECT_ID('GetAllProducts', 'P') IS NOT NULL 
    DROP PROCEDURE GetAllProducts;
GO

CREATE PROCEDURE GetAllProducts
    @IncludeUnavailable BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        p.Id,
        p.SKU,
        p.Name,
        p.CategoryId,
        c.Name as CategoryName,
        p.Description,
        p.Price,
        p.CostPrice,
        p.Stock,
        p.MinStockLevel,
        p.Size,
        p.Color,
        p.Brand,
        p.Material,
        p.Gender,
        p.IsAvailable,
        p.IsNew,
        p.Discount,
        p.Rating,
        p.CreatedDate,
        p.UpdatedDate
    FROM Products p
    LEFT JOIN Categories c ON p.CategoryId = c.Id
    WHERE @IncludeUnavailable = 1 OR p.IsAvailable = 1
    ORDER BY p.Name;
END;
GO
PRINT '✅ Процедура GetAllProducts создана';
GO

-- Процедура CreateOrder
IF OBJECT_ID('CreateOrder', 'P') IS NOT NULL 
    DROP PROCEDURE CreateOrder;
GO

CREATE PROCEDURE CreateOrder
    @UserId INT,
    @SellerId INT = NULL,
    @TotalAmount DECIMAL(18,2),
    @PaymentMethod NVARCHAR(50) = 'Банковская карта',
    @OrderItems dbo.OrderItemType READONLY,
    @OrderId INT OUTPUT,
    @OrderNumber NVARCHAR(50) OUTPUT,
    @Message NVARCHAR(200) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @OrderId = 0;
    SET @OrderNumber = '';
    SET @Message = '';
    
    BEGIN TRY
        BEGIN TRANSACTION;
        
        -- Проверяем наличие товаров
        IF NOT EXISTS (SELECT 1 FROM @OrderItems)
        BEGIN
            SET @Message = 'Нет товаров для заказа';
            ROLLBACK TRANSACTION;
            RETURN;
        END
        
        -- Проверяем наличие товара на складе
        IF EXISTS (
            SELECT 1 
            FROM @OrderItems oi
            INNER JOIN Products p ON oi.ProductId = p.Id
            WHERE p.Stock < oi.Quantity OR p.IsAvailable = 0
        )
        BEGIN
            SET @Message = 'Недостаточно товара на складе или товар недоступен';
            ROLLBACK TRANSACTION;
            RETURN;
        END
        
        -- Получаем имя клиента
        DECLARE @CustomerName NVARCHAR(200);
        SELECT @CustomerName = FullName 
        FROM Users 
        WHERE Id = @UserId;
        
        IF @CustomerName IS NULL
            SET @CustomerName = 'Клиент';
        
        -- Генерируем номер заказа
        SET @OrderNumber = 'ORD-' + FORMAT(GETDATE(), 'yyyyMMdd') + 
                          '-' + RIGHT('000' + CAST(ABS(CHECKSUM(NEWID())) % 1000 AS NVARCHAR(3)), 3);
        
        -- Если нет продавца, используем администратора
        IF @SellerId IS NULL
        BEGIN
            SELECT TOP 1 @SellerId = Id 
            FROM Users 
            WHERE Role = 'Admin' 
            ORDER BY Id;
            
            IF @SellerId IS NULL
                SET @SellerId = 1;
        END
        
        -- Вставляем заказ
        INSERT INTO Orders (
            OrderNumber,
            UserId,
            SellerId,
            ShiftId,
            OrderDate,
            Status,
            TotalAmount,
            PaymentMethod,
            PaymentStatus,
            CustomerName
        )
        VALUES (
            @OrderNumber,
            @UserId,
            @SellerId,
            NULL,
            GETDATE(),
            'Delivered',
            @TotalAmount,
            @PaymentMethod,
            'Paid',
            @CustomerName
        );
        
        SET @OrderId = SCOPE_IDENTITY();
        
        -- Вставляем детали заказа
        INSERT INTO OrderDetails (
            OrderId,
            ProductId,
            Quantity,
            UnitPrice,
            TotalPrice,
            ProductName,
            Size,
            Color
        )
        SELECT 
            @OrderId,
            oi.ProductId,
            oi.Quantity,
            p.Price,
            oi.Quantity * p.Price,
            p.Name,
            oi.Size,
            oi.Color
        FROM @OrderItems oi
        INNER JOIN Products p ON oi.ProductId = p.Id;
        
        -- Обновляем количество товара на складе
        UPDATE p
        SET 
            p.Stock = p.Stock - oi.Quantity
        FROM Products p
        INNER JOIN @OrderItems oi ON p.Id = oi.ProductId;
        
        COMMIT TRANSACTION;
        
        SET @Message = 'Заказ успешно создан, номер: ' + @OrderNumber;
        
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        
        SET @Message = 'Ошибка при создании заказа: ' + ERROR_MESSAGE();
        SET @OrderId = 0;
        SET @OrderNumber = '';
    END CATCH
END;
GO
PRINT '✅ Процедура CreateOrder создана';
GO

-- Процедура для регистрации пользователя (обновленная - без Phone и Address)
IF OBJECT_ID('RegisterUser', 'P') IS NOT NULL 
    DROP PROCEDURE RegisterUser;
GO

CREATE PROCEDURE RegisterUser
    @Username NVARCHAR(50),
    @Password NVARCHAR(100),
    @FullName NVARCHAR(100) = NULL,
    @Email NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    
    BEGIN TRY
        -- Проверяем, существует ли пользователь с таким логином
        IF EXISTS (SELECT 1 FROM Users WHERE Username = @Username)
        BEGIN
            SELECT 0 as UserId, 'Пользователь с таким логином уже существует' as Message;
            RETURN;
        END
        
        -- Проверяем email если он указан
        IF @Email IS NOT NULL AND EXISTS (SELECT 1 FROM Users WHERE Email = @Email)
        BEGIN
            SELECT 0 as UserId, 'Пользователь с таким email уже существует' as Message;
            RETURN;
        END
        
        -- Вставляем нового пользователя
        INSERT INTO Users (
            Username,
            Password,
            FullName,
            Role,
            Email,
            IsActive,
            CreatedDate
        )
        VALUES (
            @Username,
            @Password,
            @FullName,
            'Client',
            @Email,
            1,
            GETDATE()
        );
        
        DECLARE @NewUserId INT = SCOPE_IDENTITY();
        
        SELECT @NewUserId as UserId, 'Регистрация успешна' as Message;
        
    END TRY
    BEGIN CATCH
        SELECT 0 as UserId, 'Ошибка регистрации: ' + ERROR_MESSAGE() as Message;
    END CATCH
END;
GO
PRINT '✅ Процедура RegisterUser создана';
GO

-- Процедура для получения статистики
IF OBJECT_ID('GetSalesStatistics', 'P') IS NOT NULL 
    DROP PROCEDURE GetSalesStatistics;
GO

CREATE PROCEDURE GetSalesStatistics
    @StartDate DATE,
    @EndDate DATE
AS
BEGIN
    SET NOCOUNT ON;
    
    -- Общая статистика
    SELECT 
        COUNT(DISTINCT o.Id) as TotalOrders,
        COUNT(DISTINCT o.UserId) as TotalCustomers,
        SUM(o.TotalAmount) as TotalRevenue,
        AVG(o.TotalAmount) as AverageOrderValue,
        SUM(od.Quantity) as TotalItemsSold
    FROM Orders o
    LEFT JOIN OrderDetails od ON o.Id = od.OrderId
    WHERE o.OrderDate BETWEEN @StartDate AND @EndDate
      AND o.Status IN ('Delivered', 'Shipped');
    
    -- Топ 5 товаров
    SELECT TOP 5
        p.Id,
        p.Name,
        p.SKU,
        SUM(od.Quantity) as QuantitySold,
        SUM(od.TotalPrice) as Revenue
    FROM OrderDetails od
    INNER JOIN Products p ON od.ProductId = p.Id
    INNER JOIN Orders o ON od.OrderId = o.Id
    WHERE o.OrderDate BETWEEN @StartDate AND @EndDate
      AND o.Status IN ('Delivered', 'Shipped')
    GROUP BY p.Id, p.Name, p.SKU
    ORDER BY QuantitySold DESC;
    
    -- Статистика по дням
    SELECT 
        CONVERT(DATE, o.OrderDate) as OrderDate,
        COUNT(*) as OrdersCount,
        SUM(o.TotalAmount) as DailyRevenue
    FROM Orders o
    WHERE o.OrderDate BETWEEN @StartDate AND @EndDate
      AND o.Status IN ('Delivered', 'Shipped')
    GROUP BY CONVERT(DATE, o.OrderDate)
    ORDER BY OrderDate;
END;
GO
PRINT '✅ Процедура GetSalesStatistics создана';
GO

-- Процедура для изменения прав пользователя
IF OBJECT_ID('UpdateUserRole', 'P') IS NOT NULL 
    DROP PROCEDURE UpdateUserRole;
GO

CREATE PROCEDURE UpdateUserRole
    @UserId INT,
    @NewRole NVARCHAR(20),
    @Message NVARCHAR(200) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @Message = '';
    
    BEGIN TRY
        -- Проверяем, что роль валидна
        IF @NewRole NOT IN ('Admin', 'Seller', 'Client')
        BEGIN
            SET @Message = 'Некорректная роль пользователя';
            RETURN;
        END
        
        -- Обновляем роль пользователя
        UPDATE Users 
        SET Role = @NewRole
        WHERE Id = @UserId;
        
        IF @@ROWCOUNT > 0
            SET @Message = 'Роль пользователя успешно обновлена';
        ELSE
            SET @Message = 'Пользователь не найден';
            
    END TRY
    BEGIN CATCH
        SET @Message = 'Ошибка при обновлении роли: ' + ERROR_MESSAGE();
    END CATCH
END;
GO
PRINT '✅ Процедура UpdateUserRole создана';
GO

-- Процедура для резервирования товара
IF OBJECT_ID('ReserveProduct', 'P') IS NOT NULL 
    DROP PROCEDURE ReserveProduct;
GO

CREATE PROCEDURE ReserveProduct
    @ProductId INT,
    @UserId INT,
    @Quantity INT,
    @HoursToReserve INT = 24,
    @Message NVARCHAR(200) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @Message = '';
    
    BEGIN TRY
        BEGIN TRANSACTION;
        
        -- Проверяем наличие товара
        DECLARE @AvailableStock INT;
        SELECT @AvailableStock = Stock 
        FROM Products 
        WHERE Id = @ProductId AND IsAvailable = 1;
        
        IF @AvailableStock IS NULL
        BEGIN
            SET @Message = 'Товар не найден или недоступен';
            ROLLBACK TRANSACTION;
            RETURN;
        END
        
        IF @AvailableStock < @Quantity
        BEGIN
            SET @Message = 'Недостаточно товара на складе';
            ROLLBACK TRANSACTION;
            RETURN;
        END
        
        -- Резервируем товар
        INSERT INTO Reservations (
            ProductId,
            UserId,
            Quantity,
            ReservedUntil,
            Status
        )
        VALUES (
            @ProductId,
            @UserId,
            @Quantity,
            DATEADD(HOUR, @HoursToReserve, GETDATE()),
            'Active'
        );
        
        -- Обновляем количество доступного товара
        UPDATE Products
        SET Stock = Stock - @Quantity
        WHERE Id = @ProductId;
        
        COMMIT TRANSACTION;
        SET @Message = 'Товар успешно зарезервирован на 24 часа';
        
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
            
        SET @Message = 'Ошибка при резервировании товара: ' + ERROR_MESSAGE();
    END CATCH
END;
GO
PRINT '✅ Процедура ReserveProduct создана';
GO

-- Процедура для отмены резервирования
IF OBJECT_ID('CancelReservation', 'P') IS NOT NULL 
    DROP PROCEDURE CancelReservation;
GO

CREATE PROCEDURE CancelReservation
    @ReservationId INT,
    @Message NVARCHAR(200) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @Message = '';
    
    BEGIN TRY
        BEGIN TRANSACTION;
        
        DECLARE @ProductId INT, @Quantity INT;
        
        -- Получаем информацию о резервировании
        SELECT @ProductId = ProductId, @Quantity = Quantity
        FROM Reservations
        WHERE Id = @ReservationId AND Status = 'Active';
        
        IF @ProductId IS NULL
        BEGIN
            SET @Message = 'Резервирование не найдено или уже отменено';
            ROLLBACK TRANSACTION;
            RETURN;
        END
        
        -- Отменяем резервирование
        UPDATE Reservations
        SET Status = 'Cancelled'
        WHERE Id = @ReservationId;
        
        -- Возвращаем товар на склад
        UPDATE Products
        SET Stock = Stock + @Quantity
        WHERE Id = @ProductId;
        
        COMMIT TRANSACTION;
        SET @Message = 'Резервирование успешно отменено';
        
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
            
        SET @Message = 'Ошибка при отмене резервирования: ' + ERROR_MESSAGE();
    END CATCH
END;
GO
PRINT '✅ Процедура CancelReservation создана';
GO

-- Процедура для получения всех заказов
IF OBJECT_ID('GetAllOrders', 'P') IS NOT NULL 
    DROP PROCEDURE GetAllOrders;
GO

CREATE PROCEDURE GetAllOrders
    @Status NVARCHAR(50) = NULL,
    @StartDate DATE = NULL,
    @EndDate DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        o.Id,
        o.OrderNumber,
        o.OrderDate,
        o.CustomerName,
        o.TotalAmount,
        o.PaymentMethod,
        o.Status,
        o.PaymentStatus,
        u.FullName as SellerName,
        o.UserId
    FROM Orders o
    LEFT JOIN Users u ON o.SellerId = u.Id
    WHERE (@Status IS NULL OR o.Status = @Status)
      AND (@StartDate IS NULL OR CONVERT(DATE, o.OrderDate) >= @StartDate)
      AND (@EndDate IS NULL OR CONVERT(DATE, o.OrderDate) <= @EndDate)
    ORDER BY o.OrderDate DESC;
END;
GO
PRINT '✅ Процедура GetAllOrders создана';
GO

-- Процедура для обновления статуса заказа
IF OBJECT_ID('UpdateOrderStatus', 'P') IS NOT NULL 
    DROP PROCEDURE UpdateOrderStatus;
GO

CREATE PROCEDURE UpdateOrderStatus
    @OrderId INT,
    @NewStatus NVARCHAR(50),
    @Message NVARCHAR(200) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @Message = '';
    
    BEGIN TRY
        -- Проверяем валидность статуса
        IF @NewStatus NOT IN ('Pending', 'Processing', 'Shipped', 'Delivered', 'Cancelled', 'Reserved')
        BEGIN
            SET @Message = 'Некорректный статус заказа';
            RETURN;
        END
        
        -- Получаем текущий статус
        DECLARE @CurrentStatus NVARCHAR(50);
        SELECT @CurrentStatus = Status FROM Orders WHERE Id = @OrderId;
        
        IF @CurrentStatus IS NULL
        BEGIN
            SET @Message = 'Заказ не найден';
            RETURN;
        END
        
        -- Если отменяем заказ, возвращаем товары на склад
        IF @NewStatus = 'Cancelled' AND @CurrentStatus != 'Cancelled'
        BEGIN
            BEGIN TRANSACTION;
            
            -- Возвращаем товары на склад
            UPDATE p
            SET p.Stock = p.Stock + od.Quantity
            FROM Products p
            INNER JOIN OrderDetails od ON p.Id = od.ProductId
            WHERE od.OrderId = @OrderId;
            
            -- Обновляем статус заказа
            UPDATE Orders 
            SET Status = @NewStatus
            WHERE Id = @OrderId;
            
            COMMIT TRANSACTION;
        END
        ELSE
        BEGIN
            -- Просто обновляем статус
            UPDATE Orders 
            SET Status = @NewStatus
            WHERE Id = @OrderId;
        END
        
        IF @@ROWCOUNT > 0
            SET @Message = 'Статус заказа успешно обновлен';
        ELSE
            SET @Message = 'Заказ не найден';
            
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
            
        SET @Message = 'Ошибка при обновлении статуса: ' + ERROR_MESSAGE();
    END CATCH
END;
GO
PRINT '✅ Процедура UpdateOrderStatus создана';
GO

-- ============================================
-- ЗАПОЛНЯЕМ ДАННЫМИ (если таблицы пустые)
-- ============================================

-- Проверяем, есть ли пользователи
IF NOT EXISTS (SELECT 1 FROM Users)
BEGIN
    PRINT 'Добавляем тестовых пользователей...';
    
    INSERT INTO Users (Username, Password, FullName, Role, Email) VALUES
    ('admin', 'admin123', 'Администратор Системы', 'Admin', 'admin@fstudio.ru'),
    ('seller', 'seller123', 'Иванова Екатерина Сергеевна', 'Seller', 'seller@fstudio.ru'),
    ('client1', 'client123', 'Петров Иван', 'Client', 'client1@example.com'),
    ('client2', 'client123', 'Сидорова Мария', 'Client', 'client2@example.com');
    
    PRINT '✅ Добавлено 4 тестовых пользователя';
END
ELSE
BEGIN
    DECLARE @UserCount INT;
    SELECT @UserCount = COUNT(*) FROM Users;
    PRINT '✅ В таблице Users уже есть ' + CAST(@UserCount AS NVARCHAR) + ' пользователей';
END
GO

-- Проверяем, есть ли категории
IF NOT EXISTS (SELECT 1 FROM Categories)
BEGIN
    PRINT 'Добавляем категории...';
    
    INSERT INTO Categories (Name, Description, SortOrder) VALUES
    ('Мужская одежда', 'Одежда для мужчин', 1),
    ('Женская одежда', 'Одежда для женщин', 2),
    ('Детская одежда', 'Одежда для детей', 3),
    ('Верхняя одежда', 'Куртки, пальто, пуховики', 4),
    ('Аксессуары', 'Сумки, ремни, головные уборы', 5);
    
    PRINT '✅ Добавлено 5 категорий';
END
ELSE
BEGIN
    DECLARE @CatCount INT;
    SELECT @CatCount = COUNT(*) FROM Categories;
    PRINT '✅ В таблице Categories уже есть ' + CAST(@CatCount AS NVARCHAR) + ' категорий';
END
GO

-- Проверяем, есть ли товары
IF NOT EXISTS (SELECT 1 FROM Products)
BEGIN
    PRINT 'Добавляем товары...';
    
    INSERT INTO Products (SKU, Name, CategoryId, Description, Price, Stock, Size, Color, Brand, Gender, IsNew) VALUES
    ('FST-M-001', 'Рубашка офисная белая', 1, 'Классическая мужская рубашка из хлопка', 2999.00, 25, 'M', 'Белая', 'Hugo Boss', 'Male', 0),
    ('FST-M-002', 'Джинсы синие', 1, 'Классические джинсы прямого кроя', 4999.00, 18, '32/32', 'Синий', 'Levi''s', 'Male', 0),
    ('FST-M-003', 'Футболка черная', 1, 'Базовая футболка из хлопка', 1999.00, 50, 'L', 'Черный', 'Nike', 'Male', 1),
    ('FST-W-001', 'Платье красное', 2, 'Вечернее платье с открытыми плечами', 7999.00, 12, 'S', 'Красный', 'Gucci', 'Female', 0),
    ('FST-W-002', 'Блузка шелковая', 2, 'Элегантная блузка с жабо', 3299.00, 22, 'M', 'Бежевый', 'Zara', 'Female', 1),
    ('FST-W-003', 'Юбка-карандаш', 2, 'Офисная юбка из шерсти', 4599.00, 18, 'S', 'Черный', 'Mango', 'Female', 0),
    ('FST-K-001', 'Куртка детская', 3, 'Теплая куртка на синтепоне', 4599.00, 15, '134', 'Синий', 'Reima', 'Kids', 1),
    ('FST-K-002', 'Платье детское', 3, 'Нарядное платье с бантами', 2999.00, 20, '116', 'Розовый', 'Chicco', 'Kids', 0),
    ('FST-O-001', 'Пуховик зимний', 4, 'Теплый пуховик с натуральным пухом', 12999.00, 10, 'L', 'Черный', 'Canada Goose', 'Unisex', 0),
    ('FST-O-002', 'Пальто женское', 4, 'Элегантное пальто из кашемира', 8999.00, 7, 'M', 'Бежевый', 'Max Mara', 'Female', 0),
    ('FST-A-001', 'Сумка кожаная', 5, 'Сумка через плечо с золотой фурнитурой', 6999.00, 12, NULL, 'Черный', 'Michael Kors', 'Female', 0),
    ('FST-A-002', 'Ремень кожаный', 5, 'Классический ремень с пряжкой', 1999.00, 25, 'M', 'Коричневый', 'Guess', 'Male', 0);
    
    PRINT '✅ Добавлено 12 товаров';
END
ELSE
BEGIN
    DECLARE @ProdCount INT;
    SELECT @ProdCount = COUNT(*) FROM Products;
    PRINT '✅ В таблице Products уже есть ' + CAST(@ProdCount AS NVARCHAR) + ' товаров';
END
GO

-- Проверяем, есть ли смены
IF NOT EXISTS (SELECT 1 FROM Shifts)
BEGIN
    PRINT 'Добавляем тестовые смены...';
    
    -- Получаем ID продавца
    DECLARE @SellerId INT;
    SELECT @SellerId = Id FROM Users WHERE Username = 'seller';
    
    INSERT INTO Shifts (SellerId, ShiftNumber, StartTime, Status, InitialCash) VALUES
    (@SellerId, 1, DATEADD(DAY, -1, GETDATE()), 'Closed', 5000.00),
    (@SellerId, 2, GETDATE(), 'Active', 5000.00);
    
    PRINT '✅ Добавлено 2 тестовые смены';
END
ELSE
BEGIN
    DECLARE @ShiftCount INT;
    SELECT @ShiftCount = COUNT(*) FROM Shifts;
    PRINT '✅ В таблице Shifts уже есть ' + CAST(@ShiftCount AS NVARCHAR) + ' смен';
END
GO

-- Проверяем, есть ли заказы
IF NOT EXISTS (SELECT 1 FROM Orders)
BEGIN
    PRINT 'Добавляем тестовые заказы...';
    
    DECLARE @ClientId INT, @AdminId INT;
    SELECT @ClientId = Id FROM Users WHERE Username = 'client1';
    SELECT @AdminId = Id FROM Users WHERE Username = 'admin';
    
    -- Заказ 1
    INSERT INTO Orders (OrderNumber, UserId, SellerId, OrderDate, Status, TotalAmount, PaymentMethod, CustomerName)
    VALUES ('ORD-20240101-001', @ClientId, @AdminId, GETDATE(), 'Delivered', 8998.00, 'Карта', 'Петров Иван');
    
    DECLARE @OrderId1 INT = SCOPE_IDENTITY();
    
    INSERT INTO OrderDetails (OrderId, ProductId, Quantity, UnitPrice, TotalPrice, ProductName)
    VALUES 
    (@OrderId1, 1, 2, 2999.00, 5998.00, 'Рубашка офисная белая'),
    (@OrderId1, 3, 1, 2999.00, 2999.00, 'Футболка черная');
    
    -- Заказ 2
    INSERT INTO Orders (OrderNumber, UserId, SellerId, OrderDate, Status, TotalAmount, PaymentMethod, CustomerName)
    VALUES ('ORD-20240101-002', @ClientId, @AdminId, DATEADD(DAY, -1, GETDATE()), 'Delivered', 12999.00, 'Наличные', 'Петров Иван');
    
    DECLARE @OrderId2 INT = SCOPE_IDENTITY();
    
    INSERT INTO OrderDetails (OrderId, ProductId, Quantity, UnitPrice, TotalPrice, ProductName)
    VALUES 
    (@OrderId2, 9, 1, 12999.00, 12999.00, 'Пуховик зимний');
    
    PRINT '✅ Добавлено 2 тестовых заказа';
END
ELSE
BEGIN
    DECLARE @OrderCount INT;
    SELECT @OrderCount = COUNT(*) FROM Orders;
    PRINT '✅ В таблице Orders уже есть ' + CAST(@OrderCount AS NVARCHAR) + ' заказов';
END
GO

-- ============================================
-- ФИНАЛЬНАЯ ПРОВЕРКА
-- ============================================

PRINT '';
PRINT '🔍 ВЫПОЛНЯЕМ ФИНАЛЬНУЮ ПРОВЕРКУ...';
PRINT '';

DECLARE @UCount INT, @PCount INT, @CCount INT, @SCount INT, @OCount INT, @RCount INT;
SELECT @UCount = COUNT(*) FROM Users;
SELECT @PCount = COUNT(*) FROM Products;
SELECT @CCount = COUNT(*) FROM Categories;
SELECT @SCount = COUNT(*) FROM Shifts;
SELECT @OCount = COUNT(*) FROM Orders;
SELECT @RCount = COUNT(*) FROM Reservations;

PRINT '📊 СТАТИСТИКА БАЗЫ ДАННЫХ:';
PRINT '==========================================';
PRINT '   👤 Пользователей: ' + CAST(@UCount AS NVARCHAR);
PRINT '   👕 Товаров: ' + CAST(@PCount AS NVARCHAR);
PRINT '   📦 Категорий: ' + CAST(@CCount AS NVARCHAR);
PRINT '   📋 Смен: ' + CAST(@SCount AS NVARCHAR);
PRINT '   🛒 Заказов: ' + CAST(@OCount AS NVARCHAR);
PRINT '   ⏳ Резервирований: ' + CAST(@RCount AS NVARCHAR);
PRINT '';

PRINT '🔐 ДАННЫЕ ДЛЯ ВХОДА:';
PRINT '================================';
PRINT '   👑 АДМИНИСТРАТОР:';
PRINT '     • Логин: admin';
PRINT '     • Пароль: admin123';
PRINT '     • Роль: Администратор';
PRINT '';
PRINT '   💼 ПРОДАВЕЦ:';
PRINT '     • Логин: seller';
PRINT '     • Пароль: seller123';
PRINT '     • Роль: Продавец';
PRINT '';
PRINT '   👤 КЛИЕНТ:';
PRINT '     • Логин: client1';
PRINT '     • Пароль: client123';
PRINT '     • Роль: Клиент';
PRINT '';

PRINT '🔧 СОЗДАННЫЕ ОБЪЕКТЫ:';
PRINT '================================';
PRINT '   ✅ Таблицы: Users, Categories, Products, Shifts, Orders, OrderDetails, Cart, Reservations';
PRINT '   ✅ Индексы: Все необходимые индексы созданы';
PRINT '   ✅ Ограничения: Все FOREIGN KEY созданы';
PRINT '   ✅ Типы: OrderItemType';
PRINT '   ✅ Процедуры: CheckLogin, GetAllProducts, CreateOrder, RegisterUser, GetSalesStatistics, UpdateUserRole, ReserveProduct, CancelReservation, GetAllOrders, UpdateOrderStatus';
PRINT '';

PRINT '🎉 БАЗА ДАННЫХ УСПЕШНО СОЗДАНА И ГОТОВА К РАБОТЕ!';
PRINT '==========================================';
PRINT '          МАГАЗИН ОДЕЖДЫ "Ф-СТУДИЯ"';
PRINT '==========================================';
PRINT '';
PRINT '📡 СТРОКА ПОДКЛЮЧЕНИЯ:';
PRINT 'Server=localhost\SQLEXPRESS;Database=ClothingStoreDB;Trusted_Connection=True;TrustServerCertificate=True;';
PRINT '';
PRINT '⚠️  ПРИМЕЧАНИЯ:';
PRINT '• База не удаляется при повторном запуске скрипта';
PRINT '• Таблицы создаются только если их нет';
PRINT '• Тестовые данные добавляются только в пустые таблицы';
PRINT '• Все данные сохраняются между запусками';
PRINT '• Поля Phone, LastLogin и Address удалены из таблицы Users';
PRINT '• Процедуры обновлены для работы с упрощенной структурой Users';
GO

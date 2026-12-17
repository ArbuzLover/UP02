USE VeloShopikDb;
GO
IF DB_ID(N'VeloShopikDb') IS NOT NULL
BEGIN
    ALTER DATABASE [VeloShopikDb] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [VeloShopikDb];
END
GO
CREATE DATABASE [VeloShopikDb] COLLATE Cyrillic_General_CI_AS;
GO
USE [VeloShopikDb];
GO

-- Роли пользователей
CREATE TABLE dbo.Roles (
    RoleId INT IDENTITY(1,1) NOT NULL,
    RoleName NVARCHAR(50) NOT NULL,
    CONSTRAINT PK_Roles PRIMARY KEY (RoleId),
    CONSTRAINT UQ_Roles_RoleName UNIQUE (RoleName)
);
GO

-- Пользователи системы
CREATE TABLE dbo.Users (
    UserId INT IDENTITY(1,1) NOT NULL,
    RoleId INT NOT NULL,
    LastName NVARCHAR(50) NOT NULL,
    FirstName NVARCHAR(50) NOT NULL,
    Patronymic NVARCHAR(50) NULL,
    Login NVARCHAR(100) NOT NULL,
    Password NVARCHAR(50) NOT NULL,
    CONSTRAINT PK_Users PRIMARY KEY (UserId),
    CONSTRAINT UQ_Users_Login UNIQUE (Login),
    CONSTRAINT FK_Users_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles(RoleId)
);
GO

-- Категории товаров
CREATE TABLE dbo.Categories (
    CategoryId INT IDENTITY(1,1) NOT NULL,
    CategoryName NVARCHAR(100) NOT NULL,
    CONSTRAINT PK_Categories PRIMARY KEY (CategoryId),
    CONSTRAINT UQ_Categories_CategoryName UNIQUE (CategoryName)
);
GO

-- Производители
CREATE TABLE dbo.Manufacturers (
    ManufacturerId INT IDENTITY(1,1) NOT NULL,
    ManufacturerName NVARCHAR(100) NOT NULL,
    CONSTRAINT PK_Manufacturers PRIMARY KEY (ManufacturerId),
    CONSTRAINT UQ_Manufacturers_ManufacturerName UNIQUE (ManufacturerName)
);
GO

-- Поставщики
CREATE TABLE dbo.Suppliers (
    SupplierId INT IDENTITY(1,1) NOT NULL,
    SupplierName NVARCHAR(100) NOT NULL,
    CONSTRAINT PK_Suppliers PRIMARY KEY (SupplierId),
    CONSTRAINT UQ_Suppliers_SupplierName UNIQUE (SupplierName)
);
GO

-- Единицы измерения
CREATE TABLE dbo.Units (
    UnitId INT IDENTITY(1,1) NOT NULL,
    UnitName NVARCHAR(20) NOT NULL,
    CONSTRAINT PK_Units PRIMARY KEY (UnitId),
    CONSTRAINT UQ_Units_UnitName UNIQUE (UnitName)
);
GO

-- Товары
CREATE TABLE dbo.Products (
    ProductId INT IDENTITY(1,1) NOT NULL,
    Article NVARCHAR(20) NOT NULL,
    Name NVARCHAR(250) NOT NULL,
    UnitId INT NOT NULL,
    Price DECIMAL(10,2) NOT NULL,
    SupplierId INT NOT NULL,
    ManufacturerId INT NOT NULL,
    CategoryId INT NOT NULL,
    DiscountPercent DECIMAL(5,2) NOT NULL,
    StockQuantity INT NOT NULL,
    Description NVARCHAR(MAX) NULL,
    PhotoPath NVARCHAR(260) NULL,
    CONSTRAINT PK_Products PRIMARY KEY (ProductId),
    CONSTRAINT UQ_Products_Article UNIQUE (Article),
    CONSTRAINT FK_Products_Units FOREIGN KEY (UnitId) REFERENCES dbo.Units(UnitId),
    CONSTRAINT FK_Products_Suppliers FOREIGN KEY (SupplierId) REFERENCES dbo.Suppliers(SupplierId),
    CONSTRAINT FK_Products_Manufacturers FOREIGN KEY (ManufacturerId) REFERENCES dbo.Manufacturers(ManufacturerId),
    CONSTRAINT FK_Products_Categories FOREIGN KEY (CategoryId) REFERENCES dbo.Categories(CategoryId),
    CONSTRAINT CK_Products_Price CHECK (Price >= 0),
    CONSTRAINT CK_Products_Discount CHECK (DiscountPercent >= 0 AND DiscountPercent <= 100),
    CONSTRAINT CK_Products_Stock CHECK (StockQuantity >= 0)
);
GO

-- Пункты выдачи
CREATE TABLE dbo.PickupPoints (
    PickupPointId INT IDENTITY(1,1) NOT NULL,
    PostalCode CHAR(6) NOT NULL,
    City NVARCHAR(50) NOT NULL,
    Street NVARCHAR(100) NOT NULL,
    House NVARCHAR(20) NULL,
    CONSTRAINT PK_PickupPoints PRIMARY KEY (PickupPointId)
);
GO

-- Статусы заказов
CREATE TABLE dbo.OrderStatuses (
    StatusId INT IDENTITY(1,1) NOT NULL,
    StatusName NVARCHAR(50) NOT NULL,
    CONSTRAINT PK_OrderStatuses PRIMARY KEY (StatusId),
    CONSTRAINT UQ_OrderStatuses_StatusName UNIQUE (StatusName)
);
GO

-- Заказы
CREATE TABLE dbo.Orders (
    OrderId INT IDENTITY(1,1) NOT NULL,
    UserId INT NOT NULL,
    StatusId INT NOT NULL,
    PickupPointId INT NOT NULL,
    OrderDate DATE NOT NULL,
    DeliveryDate DATE NOT NULL,
    ReceiveCode INT NOT NULL,
    CONSTRAINT PK_Orders PRIMARY KEY (OrderId),
    CONSTRAINT UQ_Orders_ReceiveCode UNIQUE (ReceiveCode),
    CONSTRAINT FK_Orders_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(UserId),
    CONSTRAINT FK_Orders_OrderStatuses FOREIGN KEY (StatusId) REFERENCES dbo.OrderStatuses(StatusId),
    CONSTRAINT FK_Orders_PickupPoints FOREIGN KEY (PickupPointId) REFERENCES dbo.PickupPoints(PickupPointId),
    CONSTRAINT CK_Orders_Dates CHECK (DeliveryDate >= OrderDate)
);
GO

-- Состав заказа
CREATE TABLE dbo.OrderItems (
    OrderId INT NOT NULL,
    ProductId INT NOT NULL,
    Quantity INT NOT NULL,
    CONSTRAINT PK_OrderItems PRIMARY KEY (OrderId, ProductId),
    CONSTRAINT FK_OrderItems_Orders FOREIGN KEY (OrderId) REFERENCES dbo.Orders(OrderId) ON DELETE CASCADE,
    CONSTRAINT FK_OrderItems_Products FOREIGN KEY (ProductId) REFERENCES dbo.Products(ProductId),
    CONSTRAINT CK_OrderItems_Quantity CHECK (Quantity > 0)
);
GO

CREATE INDEX IX_Products_CategoryId ON dbo.Products(CategoryId);
CREATE INDEX IX_Products_SupplierId ON dbo.Products(SupplierId);
CREATE INDEX IX_Products_ManufacturerId ON dbo.Products(ManufacturerId);
CREATE INDEX IX_Orders_UserId ON dbo.Orders(UserId);
CREATE INDEX IX_OrderItems_ProductId ON dbo.OrderItems(ProductId);
GO

-- ===================== НАПОЛНЕНИЕ СПРАВОЧНИКОВ И ДАННЫМИ =====================

SET IDENTITY_INSERT dbo.Roles ON;
INSERT INTO dbo.Roles (RoleId, RoleName) VALUES
    (1, N'Администратор'),
    (2, N'Менеджер'),
    (3, N'Авторизированный клиент');
SET IDENTITY_INSERT dbo.Roles OFF;
GO

SET IDENTITY_INSERT dbo.Users ON;
INSERT INTO dbo.Users (UserId, RoleId, LastName, FirstName, Patronymic, Login, Password) VALUES
    (1, 1, N'Никифорова', N'Весения', N'Николаевна', N'94d5ous@gmail.com', N'uzWC67'),
    (2, 1, N'Сазонов', N'Руслан', N'Германович', N'uth4iz@mail.com', N'2L6KZG'),
    (3, 1, N'Одинцов', N'Серафим', N'Артёмович', N'5d4zbu@tutanota.com', N'rwVDh9'),
    (4, 2, N'Ситдикова', N'Елена', N'Анатольевна', N'ptec8ym@yahoo.com', N'LdNyos'),
    (5, 2, N'Ворсин', N'Петр', N'Евгеньевич', N'1qz4kw@mail.com', N'gynQMT'),
    (6, 2, N'Старикова', N'Елена', N'Павловна', N'4np6se@mail.com', N'AtnDjr'),
    (7, 3, N'Никифорова', N'Анна', N'Семеновна', N'yzls62@outlook.com', N'JlFRCZ'),
    (8, 3, N'Стелина', N'Евгения', N'Петровна', N'1diph5e@tutanota.com', N'8ntwUp'),
    (9, 3, N'Михайлюк', N'Анна', N'Вячеславовна', N'tjde7c@yahoo.com', N'YOyhfR'),
    (10, 3, N'Степанов', N'Михаил', N'Артёмович', N'wpmrc3do@tutanota.com', N'RSbvHv'),
    (11, 1, N'Анисимов', N'Алексей', N'Николаевич', N'admin', N'123456'),
    (12, 2, N'Анисимов', N'Алексей', N'Николаевич', N'manager', N'123456'),
    (13, 3, N'Анисимов', N'Алексей', N'Николаевич', N'client', N'123456');
SET IDENTITY_INSERT dbo.Users OFF;
GO

SET IDENTITY_INSERT dbo.Categories ON;
INSERT INTO dbo.Categories (CategoryId, CategoryName) VALUES
    (1, N'Велосипед взрослый горный'),
    (2, N'Велосипед городской подростковый'),
    (3, N'Велосипед городской взрослый'),
    (4, N'Велосипед детский горный'),
    (5, N'Велосипед детский городской');
SET IDENTITY_INSERT dbo.Categories OFF;
GO

SET IDENTITY_INSERT dbo.Manufacturers ON;
INSERT INTO dbo.Manufacturers (ManufacturerId, ManufacturerName) VALUES
    (1, N'Slash'),
    (2, N'Shimano'),
    (3, N'Skill bike'),
    (4, N'NEXT'),
    (5, N'Aero'),
    (6, N'Fizard'),
    (7, N'kari');
SET IDENTITY_INSERT dbo.Manufacturers OFF;
GO

SET IDENTITY_INSERT dbo.Suppliers ON;
INSERT INTO dbo.Suppliers (SupplierId, SupplierName) VALUES
    (1, N'ВелоСтрана'),
    (2, N'ЯндексМаркет'),
    (3, N'Скилс'),
    (4, N'ПерспективаГрупп'),
    (5, N'kari');
SET IDENTITY_INSERT dbo.Suppliers OFF;
GO

SET IDENTITY_INSERT dbo.Units ON;
INSERT INTO dbo.Units (UnitId, UnitName) VALUES
    (1, N'шт.');
SET IDENTITY_INSERT dbo.Units OFF;
GO

SET IDENTITY_INSERT dbo.Products ON;
INSERT INTO dbo.Products (ProductId, Article, Name, UnitId, Price, SupplierId, ManufacturerId, CategoryId, DiscountPercent, StockQuantity, Description, PhotoPath) VALUES
    (1, N'А112Т4', N'Велосипед взрослый горный Slash Stream 27.5 колеса (2025) 17" Черный (162-172 см)', 1, 19775.00, 1, 1, 1, 30.00, 15, N'Горный велосипед Slash Stream 27.5 (2025) – легкий и надежный компаньон для поездок по пересеченной местности. Мощные шатуны интенсивно передают усилия мышц на вал каретки.', N'Images/Products/1.jpg'),
    (2, N'G843H5', N'Велосипед взрослый горный Slash Stream 27.5 колеса (2025) 19" Синий (172-182 см)', 1, 19791.00, 1, 1, 1, 30.00, 9, N'В комплектацию включены дисковые механические тормоза RPT DSC-310. Особый упор разработчики рамы данной модели сделали на увеличение прочности мест наибольшей нагрузки.', N'Images/Products/2.jpg'),
    (3, N'D325D4', N'Велосипед городской подростковый серый', 1, 9919.00, 2, 2, 2, 5.00, 12, N'Городской подростковый велосипед - идеальный выбор для активного образа жизни! Откройте для себя комфорт и свободу передвижения с нашим стильным городским велосипедом.', N'Images/Products/3.jpg'),
    (4, N'S432T5', N'Велосипед Skill Bike 3051, городской, 21 скорость, сталь, 29" колеса, черно-красный', 1, 16442.00, 3, 3, 3, 15.00, 15, N'SKILL BIKE модель 3051 - горный велосипед на спицах, обеспечивающий уверенную и комфортную езду как по городским улицам, так и по горной местности.', N'Images/Products/4.jpg'),
    (5, N'F325D4', N'Велосипед Skillbike 3052, горный, складной, рама 17 дюймов, колеса 26 дюймов, 21 скорость', 1, 17985.00, 3, 3, 1, 18.00, 50, N'SKILL BIKE модель 3052 - велосипед складной, предназначен для тех, кто ценит комфорт, стиль и максимальную мобильность. Горный велосипед легко помещается в багажник и идеально подходит для активных поездок в городской суете.', N'Images/Products/5.jpg'),
    (6, N'G432G6', N'Велосипед Skill Bike 3053, горный, двухподвесный, рама 17 дюймов, колеса 26 дюймов, 21 скорость', 1, 17621.00, 3, 3, 1, 20.00, 0, N'SKILL BIKE модель 3053 - горный велосипед на литых дисках, имеет амортизаторы как на переднем, так и на заднем колесе.', N'Images/Products/6.jpg'),
    (7, N'H542F5', N'Велосипед MILANO M300, горный, для взрослых, 26", 7 скоростей', 1, 13509.00, 4, 4, 1, 4.00, 5, N'Горный велосипед MILANO M300 с диаметром колес 26 дюйма подойдет для подростков и взрослых, без усилий позволит преодолевать любые непроходимые каменистые поверхности и зоны бездорожья.', N'Images/Products/7.jpg'),
    (8, N'C346F5', N'Горный велосипед скоростной, колёса 24", рама - 14", черно-красный', 1, 15212.00, 4, 5, 4, 5.00, 4, N'Горный велосипед – это надежный и стильный выбор для любителей активного отдыха. Удобное седло из искусственной кожи и наличие подножки добавляют удобства во время поездок.', N'Images/Products/8.jpg'),
    (9, N'F256G6', N'26" Велосипед Fizard, 15" алюминий, дисковые тормоза, 21 скорость, серый', 1, 15126.00, 4, 6, 4, 25.00, 3, N'Горный велосипед Fizard — надёжный универсальный маунтинбайк для города и бездорожья.', N'Images/Products/9.jpg'),
    (10, N'J532V5', N'Велосипед двухколесный детский 14 дюймов, со светящимися колесами, черный', 1, 6417.00, 5, 7, 5, 8.00, 6, N'Велосипед двухколесный детский 14 дюймов от Kari - это надежный и безопасный транспорт для вашего ребенка.', NULL);
SET IDENTITY_INSERT dbo.Products OFF;
GO

SET IDENTITY_INSERT dbo.PickupPoints ON;
INSERT INTO dbo.PickupPoints (PickupPointId, PostalCode, City, Street, House) VALUES
    (1, N'420151', N'Лесной', N'ул. Вишневая', N'32'),
    (2, N'125061', N'Лесной', N'ул. Подгорная', N'8'),
    (3, N'630370', N'Лесной', N'ул. Шоссейная', N'24'),
    (4, N'400562', N'Лесной', N'ул. Зеленая', N'32'),
    (5, N'614510', N'Лесной', N'ул. Маяковского', N'47'),
    (6, N'410542', N'Лесной', N'ул. Светлая', N'46'),
    (7, N'620839', N'Лесной', N'ул. Цветочная', N'8'),
    (8, N'443890', N'Лесной', N'ул. Коммунистическая', N'1'),
    (9, N'603379', N'Лесной', N'ул. Спортивная', N'46'),
    (10, N'603721', N'Лесной', N'ул. Гоголя', N'41'),
    (11, N'410172', N'Лесной', N'ул. Северная', N'13'),
    (12, N'614611', N'Лесной', N'ул. Молодежная', N'50'),
    (13, N'454311', N'Лесной', N'ул. Новая', N'19'),
    (14, N'660007', N'Лесной', N'ул. Октябрьская', N'19'),
    (15, N'603036', N'Лесной', N'ул. Садовая', N'4'),
    (16, N'394060', N'Лесной', N'ул. Фрунзе', N'43'),
    (17, N'410661', N'Лесной', N'ул. Школьная', N'50'),
    (18, N'625590', N'Лесной', N'ул. Коммунистическая', N'20'),
    (19, N'625683', N'Лесной', N'ул. 8 Марта', NULL),
    (20, N'450983', N'Лесной', N'ул. Комсомольская', N'26'),
    (21, N'394782', N'Лесной', N'ул. Чехова', N'3'),
    (22, N'603002', N'Лесной', N'ул. Дзержинского', N'28'),
    (23, N'450558', N'Лесной', N'ул. Набережная', N'30'),
    (24, N'344288', N'Лесной', N'ул. Чехова', N'1'),
    (25, N'614164', N'Лесной', N'ул. Степная', N'30'),
    (26, N'394242', N'Лесной', N'ул. Коммунистическая', N'43'),
    (27, N'660540', N'Лесной', N'ул. Солнечная', N'25'),
    (28, N'125837', N'Лесной', N'ул. Шоссейная', N'40'),
    (29, N'125703', N'Лесной', N'ул. Партизанская', N'49'),
    (30, N'625283', N'Лесной', N'ул. Победы', N'46'),
    (31, N'614753', N'Лесной', N'ул. Полевая', N'35'),
    (32, N'426030', N'Лесной', N'ул. Маяковского', N'44'),
    (33, N'450375', N'Лесной', N'ул. Клубная', N'44'),
    (34, N'625560', N'Лесной', N'ул. Некрасова', N'12'),
    (35, N'630201', N'Лесной', N'ул. Комсомольская', N'17'),
    (36, N'190949', N'Лесной', N'ул. Мичурина', N'26');
SET IDENTITY_INSERT dbo.PickupPoints OFF;
GO

SET IDENTITY_INSERT dbo.OrderStatuses ON;
INSERT INTO dbo.OrderStatuses (StatusId, StatusName) VALUES
    (1, N'Новый'),
    (2, N'Завершен');
SET IDENTITY_INSERT dbo.OrderStatuses OFF;
GO

SET IDENTITY_INSERT dbo.Orders ON;
INSERT INTO dbo.Orders (OrderId, UserId, StatusId, PickupPointId, OrderDate, DeliveryDate, ReceiveCode) VALUES
    (1, 10, 1, 1, '20230227', '20230420', 901),
    (2, 1, 1, 11, '20220928', '20230421', 902),
    (3, 2, 1, 2, '20230321', '20230422', 903),
    (4, 3, 2, 11, '20230220', '20230423', 904),
    (5, 10, 2, 2, '20230317', '20230424', 905),
    (6, 1, 2, 15, '20230301', '20230425', 906),
    (7, 2, 2, 3, '20230228', '20230426', 907),
    (8, 3, 1, 19, '20230331', '20230427', 908),
    (9, 10, 1, 5, '20230402', '20230428', 909),
    (10, 10, 1, 19, '20230403', '20230429', 910);
SET IDENTITY_INSERT dbo.Orders OFF;
GO

INSERT INTO dbo.OrderItems (OrderId, ProductId, Quantity) VALUES
    (1, 1, 2),
    (1, 2, 2),
    (2, 2, 1),
    (2, 1, 1),
    (3, 3, 10),
    (3, 4, 10),
    (4, 5, 5),
    (4, 3, 4),
    (5, 6, 20),
    (5, 7, 20),
    (6, 1, 2),
    (6, 2, 2),
    (7, 8, 3),
    (7, 9, 3),
    (8, 5, 1),
    (8, 6, 1),
    (9, 10, 5),
    (9, 9, 1),
    (10, 9, 5),
    (10, 10, 5);
GO

-- ===================== ПРОВЕРОЧНЫЕ ЗАПРОСЫ =====================
/*
SELECT COUNT(*) AS Products   FROM dbo.Products;
SELECT COUNT(*) AS Users      FROM dbo.Users;
SELECT COUNT(*) AS Orders     FROM dbo.Orders;
SELECT COUNT(*) AS OrderItems FROM dbo.OrderItems;
SELECT COUNT(*) AS Pickups    FROM dbo.PickupPoints;
*/

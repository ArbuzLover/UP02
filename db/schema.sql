/*
  Скрипт создания и первичного наполнения базы данных «ToyShopikDb»
  Информационная система ООО «МирИгрушек» (продажа игрушек).
  СУБД: Microsoft SQL Server 2019+ (SSMS / sqlcmd).  Нормальная форма: 3НФ.
  Скрипт можно выполнять повторно: существующая БД пересоздаётся.
  Источник данных: файлы заказчика import (Tovar, user_import, Заказ_import, Пункты выдачи_import).
  Правила подготовки данных см. docs/import_notes.md.
*/
USE ToyShopikDb;
GO
IF DB_ID(N'ToyShopikDb') IS NOT NULL
BEGIN
    ALTER DATABASE [ToyShopikDb] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [ToyShopikDb];
END
GO
CREATE DATABASE [ToyShopikDb] COLLATE Cyrillic_General_CI_AS;
GO
USE [ToyShopikDb];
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
    (1, 1, N'Ворсин', N'Петр', N'Евгеньевич', N'94d5ous@gmail.com', N'uzWC67'),
    (2, 1, N'Старикова', N'Елена', N'Павловна', N'uth4iz@mail.com', N'2L6KZG'),
    (3, 1, N'Одинцов', N'Серафим', N'Артёмович', N'yzls62@outlook.com', N'JlFRCZ'),
    (4, 2, N'Михайлюк', N'Анна', N'Вячеславовна', N'1diph5e@tutanota.com', N'8ntwUp'),
    (5, 2, N'Ситдикова', N'Елена', N'Анатольевна', N'tjde7c@yahoo.com', N'YOyhfR'),
    (6, 2, N'Никифорова', N'Весения', N'Николаевна', N'wpmrc3do@tutanota.com', N'RSbvHv'),
    (7, 3, N'Степанов', N'Михаил', N'Артёмович', N'5d4zbu@tutanota.com', N'rwVDh9'),
    (8, 3, N'Ворсин', N'Петр', N'Евгеньевич', N'ptec8ym@yahoo.com', N'LdNyos'),
    (9, 3, N'Старикова', N'Елена', N'Павловна', N'1qz4kw@mail.com', N'gynQMT'),
    (10, 3, N'Сазонов', N'Руслан', N'Германович', N'4np6se@mail.com', N'AtnDjr'),
    (11, 1, N'Анисимов', N'Алексей', N'Николаевич', N'admin', N'123456'),
    (12, 2, N'Анисимов', N'Алексей', N'Николаевич', N'manager', N'123456'),
    (13, 3, N'Анисимов', N'Алексей', N'Николаевич', N'client', N'123456');
SET IDENTITY_INSERT dbo.Users OFF;
GO

SET IDENTITY_INSERT dbo.Categories ON;
INSERT INTO dbo.Categories (CategoryId, CategoryName) VALUES
    (1, N'Игровой набор'),
    (2, N'Конструктор'),
    (3, N'Детский музыкальный инструмент'),
    (4, N'Машинка');
SET IDENTITY_INSERT dbo.Categories OFF;
GO

SET IDENTITY_INSERT dbo.Manufacturers ON;
INSERT INTO dbo.Manufacturers (ManufacturerId, ManufacturerName) VALUES
    (1, N'ABSпластик'),
    (2, N'BambiniFelici'),
    (3, N'Junion');
SET IDENTITY_INSERT dbo.Manufacturers OFF;
GO

SET IDENTITY_INSERT dbo.Suppliers ON;
INSERT INTO dbo.Suppliers (SupplierId, SupplierName) VALUES
    (1, N'Pikeshop'),
    (2, N'Playbig'),
    (3, N'Knauf'),
    (4, N'CHILITOY'),
    (5, N'Vinylon');
SET IDENTITY_INSERT dbo.Suppliers OFF;
GO

SET IDENTITY_INSERT dbo.Units ON;
INSERT INTO dbo.Units (UnitId, UnitName) VALUES
    (1, N'шт.');
SET IDENTITY_INSERT dbo.Units OFF;
GO

SET IDENTITY_INSERT dbo.Products ON;
INSERT INTO dbo.Products (ProductId, Article, Name, UnitId, Price, SupplierId, ManufacturerId, CategoryId, DiscountPercent, StockQuantity, Description, PhotoPath) VALUES
    (1, N'PMEZMH', N'Детский игровой набор машинок Щенячий патруль / Dogs mini . 9 героев + 9 инерфионных машинок', 1, 1414.00, 1, 1, 1, 22.00, 50, N'Детский набор машинок с героями мультсериала «Щенячий патруль» подойдет как для мальчиков, так и для девочек. В детский набор входит 9 фигурок щенков спасателей.', N'Images/Products/1.jpg'),
    (2, N'BPV4MM', N'Конструктор Гарри Поттер Сова Букля 630 деталей совместим с lego harry potter, лего совместимый)', 1, 771.00, 2, 1, 2, 15.00, 26, N'Коллекционная модель Букля состоит из множества потрясающих элементов, а также специального механизма внутри. С его помощью можно плавно поднимать-опускать крылья птицы.', N'Images/Products/2.jpg'),
    (3, N'JVL42J', N'Музыкальные инструменты для детей, ксилофон, барабаны, развивающие игрушки, игрушки для детей', 1, 2750.00, 2, 2, 3, 15.00, 0, N'Откройте мир музыки для вашего ребенка с этой уникальной игрушкой! Это многофункциональное музыкальное чудо объединяет в себе всё, что нужно для творческого развития.', N'Images/Products/3.jpg'),
    (4, N'F895RB', N'Машинка игрушка диско шар светящаяся музыкальная', 1, 368.00, 3, 1, 4, 6.00, 7, N'Светящаяся музыкальная машина с диско шаром переливается разными цветами, играет ритмичные мелодии, объезжает препятствия и крутится, поэтому с ней точно не будет скучно.', N'Images/Products/4.jpg'),
    (5, N'3XBOTN', N'Игровой набор Hot Wheels Action Loop Cyclone Challenge Track, с машинкой и удобным хранением, HTK16', 1, 3426.00, 3, 2, 1, 10.00, 21, N'Игровой набор Hot Wheels Action Loop Cyclone Challenge Track - это уникальная игра, которая позволит вам испытать себя и своих друзей в скорости и ловкости. Этот набор состоит из металлической дорожки с циклоном, которая создает потрясающий эффект и добавляет дополнительную сложность в игру.', N'Images/Products/5.jpg'),
    (6, N'3L7RCZ', N'Игровой набор с деревянными машинками Стройплощадка Кран-Паркс, Junion', 1, 7400.00, 3, 3, 1, 15.00, 0, N'Игровой набор «Стройплощадка Кран-Паркс Junion» — это большая игрушечная парковка с деревянными машинками и настоящим подъёмным краном, придуманная в Яндексе настоящими родителями.', N'Images/Products/6.jpg'),
    (7, N'S72AM3', N'Синтезатор детский с микрофоном 61 клавиша', 1, 1749.00, 4, 3, 3, 10.00, 35, N'Откройте для ребенка дверь в мир музыки с детским синтезатором! Этот компактный инструмент с микрофоном станет верным другом для юных музыкантов, помогая им развивать творческий потенциал и получать удовольствие от игры.', N'Images/Products/7.jpg'),
    (8, N'2G3280', N'Деревянный игровой набор JUNION Стройплощадка "Кран-Паркс" с подъёмным, строительным краном и машинками, 18 предметов, подвижные элементы', 1, 1624.00, 5, 3, 1, 9.00, 20, N'Игровой набор «Стройплощадка Кран-Паркс Junion» — это большая игрушечная парковка с деревянными машинками и настоящим подъёмным краном, придуманная в Яндексе настоящими родителями.', N'Images/Products/8.jpg'),
    (9, N'MIO8YV', N'Музыкальная игрушка интерактивная Пульт, детский прорезыватель для малышей', 1, 305.00, 5, 2, 3, 9.00, 31, N'Музыкальная игрушка интерактивная Пульт, детский прорезыватель для малышей', N'Images/Products/9.jpg'),
    (10, N'UER2QD', N'Большой набор опытов и экспериментов для детей 14 в 1', 1, 2506.00, 5, 2, 1, 8.00, 27, N'Большой набор опытов и экспериментов для детей 14 в 1', N'Images/Products/10.jpg');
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
    (1, N'Завершен'),
    (2, N'Новый');
SET IDENTITY_INSERT dbo.OrderStatuses OFF;
GO

SET IDENTITY_INSERT dbo.Orders ON;
INSERT INTO dbo.Orders (OrderId, UserId, StatusId, PickupPointId, OrderDate, DeliveryDate, ReceiveCode) VALUES
    (1, 7, 1, 1, '20250227', '20250420', 901),
    (2, 8, 1, 11, '20240928', '20250421', 902),
    (3, 9, 1, 2, '20250321', '20250422', 903),
    (4, 10, 1, 11, '20250220', '20250423', 904),
    (5, 7, 1, 2, '20250317', '20250424', 905),
    (6, 8, 1, 15, '20250301', '20250425', 906),
    (7, 9, 1, 3, '20250228', '20250426', 907),
    (8, 10, 2, 19, '20250331', '20250427', 908),
    (9, 9, 2, 5, '20250402', '20250428', 909),
    (10, 10, 2, 19, '20250403', '20250429', 910);
SET IDENTITY_INSERT dbo.Orders OFF;
GO

INSERT INTO dbo.OrderItems (OrderId, ProductId, Quantity) VALUES
    (1, 1, 2),
    (1, 2, 2),
    (2, 3, 1),
    (2, 4, 1),
    (3, 5, 10),
    (3, 6, 10),
    (4, 7, 5),
    (4, 8, 4),
    (5, 9, 2),
    (5, 10, 2),
    (6, 1, 2),
    (6, 2, 2),
    (7, 3, 1),
    (7, 4, 1),
    (8, 5, 10),
    (8, 6, 10),
    (9, 7, 5),
    (9, 8, 4),
    (10, 9, 2),
    (10, 10, 2);
GO

-- ===================== ПРОВЕРОЧНЫЕ ЗАПРОСЫ =====================
/*
SELECT COUNT(*) AS Products   FROM dbo.Products;
SELECT COUNT(*) AS Users      FROM dbo.Users;
SELECT COUNT(*) AS Orders     FROM dbo.Orders;
SELECT COUNT(*) AS OrderItems FROM dbo.OrderItems;
SELECT COUNT(*) AS Pickups    FROM dbo.PickupPoints;
*/

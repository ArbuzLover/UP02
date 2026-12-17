/*
  Скрипт создания и первичного наполнения базы данных «StroyShopikDb»
  Информационная система ООО «СтройМатериалы» (продажа строительных материалов).
  СУБД: Microsoft SQL Server 2019+ (SSMS / sqlcmd).  Нормальная форма: 3НФ.
  Скрипт можно выполнять повторно: существующая БД пересоздаётся.
  Источник данных: файлы заказчика import (Tovar, user_import, Заказ_import, Пункты выдачи_import).
  Правила подготовки данных см. docs/import_notes.md.
*/
USE StroyShopikDb;
GO
IF DB_ID(N'StroyShopikDb') IS NOT NULL
BEGIN
    ALTER DATABASE [StroyShopikDb] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [StroyShopikDb];
END
GO
CREATE DATABASE [StroyShopikDb] COLLATE Cyrillic_General_CI_AS;
GO
USE [StroyShopikDb];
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
    (4, 2, N'Степанов', N'Михаил', N'Артёмович', N'1diph5e@tutanota.com', N'8ntwUp'),
    (5, 2, N'Ворсин', N'Петр', N'Евгеньевич', N'tjde7c@yahoo.com', N'YOyhfR'),
    (6, 2, N'Старикова', N'Елена', N'Павловна', N'wpmrc3do@tutanota.com', N'RSbvHv'),
    (7, 3, N'Михайлюк', N'Анна', N'Вячеславовна', N'5d4zbu@tutanota.com', N'rwVDh9'),
    (8, 3, N'Ситдикова', N'Елена', N'Анатольевна', N'ptec8ym@yahoo.com', N'LdNyos'),
    (9, 3, N'Никифорова', N'Весения', N'Николаевна', N'1qz4kw@mail.com', N'gynQMT'),
    (10, 3, N'Сазонов', N'Руслан', N'Германович', N'4np6se@mail.com', N'AtnDjr'),
    (11, 1, N'Анисимов', N'Алексей', N'Николаевич', N'admin', N'123456'),
    (12, 2, N'Анисимов', N'Алексей', N'Николаевич', N'manager', N'123456'),
    (13, 3, N'Анисимов', N'Алексей', N'Николаевич', N'client', N'123456');
SET IDENTITY_INSERT dbo.Users OFF;
GO

SET IDENTITY_INSERT dbo.Categories ON;
INSERT INTO dbo.Categories (CategoryId, CategoryName) VALUES
    (1, N'Общестроительные материалы'),
    (2, N'Стеновые и фасадные материалы'),
    (3, N'Сухие строительные смеси и гидроизоляция'),
    (4, N'Ручной инструмент'),
    (5, N'Защита лица, глаз, головы');
SET IDENTITY_INSERT dbo.Categories OFF;
GO

SET IDENTITY_INSERT dbo.Manufacturers ON;
INSERT INTO dbo.Manufacturers (ManufacturerId, ManufacturerName) VALUES
    (1, N'М500'),
    (2, N'Изостронг'),
    (3, N'Knauf'),
    (4, N'MixMaster'),
    (5, N'ЛСР'),
    (6, N'ВОЛМА'),
    (7, N'Vinylon'),
    (8, N'Павловский завод'),
    (9, N'Weber'),
    (10, N'Hesler'),
    (11, N'Armero'),
    (12, N'Wenzo Roma'),
    (13, N'KILIMGRIN'),
    (14, N'Исток'),
    (15, N'RUIZ'),
    (16, N'Husqvarna'),
    (17, N'Delta');
SET IDENTITY_INSERT dbo.Manufacturers OFF;
GO

SET IDENTITY_INSERT dbo.Suppliers ON;
INSERT INTO dbo.Suppliers (SupplierId, SupplierName) VALUES
    (1, N'М500'),
    (2, N'Изостронг'),
    (3, N'Knauf'),
    (4, N'MixMaster'),
    (5, N'ЛСР'),
    (6, N'ВОЛМА'),
    (7, N'Vinylon'),
    (8, N'Павловский завод'),
    (9, N'Weber'),
    (10, N'Hesler'),
    (11, N'Armero'),
    (12, N'Wenzo Roma'),
    (13, N'KILIMGRIN'),
    (14, N'Исток'),
    (15, N'RUIZ'),
    (16, N'Husqvarna'),
    (17, N'Delta');
SET IDENTITY_INSERT dbo.Suppliers OFF;
GO

SET IDENTITY_INSERT dbo.Units ON;
INSERT INTO dbo.Units (UnitId, UnitName) VALUES
    (1, N'шт.');
SET IDENTITY_INSERT dbo.Units OFF;
GO

SET IDENTITY_INSERT dbo.Products ON;
INSERT INTO dbo.Products (ProductId, Article, Name, UnitId, Price, SupplierId, ManufacturerId, CategoryId, DiscountPercent, StockQuantity, Description, PhotoPath) VALUES
    (1, N'PMEZMH', N'Цемент', 1, 440.00, 1, 1, 1, 8.00, 34, N'Цемент Евроцемент М500 Д0 ЦЕМ I 42,5 50 кг', N'Images/Products/pmezmh.jpg'),
    (2, N'BPV4MM', N'Пленка техническая', 1, 8.00, 2, 2, 1, 8.00, 2, N'Пленка техническая полиэтиленовая Изостронг 60 мк 3 м рукав 1,5 м, пог.м', N'Images/Products/bpv4mm.jpg'),
    (3, N'JVL42J', N'Пленка техническая', 1, 13.00, 2, 2, 1, 4.00, 34, N'Пленка техническая полиэтиленовая Изостронг 100 мк 3 м рукав 1,5 м, пог.м', N'Images/Products/jvl42j.jpg'),
    (4, N'F895RB', N'Песок строительный', 1, 102.00, 3, 3, 1, 6.00, 7, N'Песок строительный 50 кг', N'Images/Products/f895rb.jpg'),
    (5, N'3XBOTN', N'Керамзит фракция', 1, 110.00, 4, 4, 1, 5.00, 21, N'Керамзит фракция 10-20 мм 0,05 куб.м', N'Images/Products/3xbotn.jpg'),
    (6, N'3L7RCZ', N'Газобетон', 1, 7400.00, 5, 5, 2, 2.00, 20, N'Газобетон ЛСР 100х250х625 мм D400', N'Images/Products/3l7rcz.jpg'),
    (7, N'S72AM3', N'Пазогребневая плита', 1, 500.00, 6, 6, 2, 5.00, 35, N'Пазогребневая плита ВОЛМА Гидро 667х500х80 мм полнотелая', N'Images/Products/s72am3.jpg'),
    (8, N'2G3280', N'Угол наружный', 1, 795.00, 7, 7, 2, 9.00, 20, N'Угол наружный Vinylon 3050 мм серо-голубой', N'Images/Products/2g3280.jpg'),
    (9, N'MIO8YV', N'Кирпич', 1, 30.00, 6, 6, 2, 9.00, 31, N'Кирпич рядовой Боровичи полнотелый М150 250х120х65 мм 1NF', N'Images/Products/mio8yv.jpg'),
    (10, N'UER2QD', N'Скоба для пазогребневой плиты', 1, 25.00, 3, 3, 2, 8.00, 27, N'Скоба для пазогребневой плиты Knauf С1 120х100 мм', N'Images/Products/uer2qd.jpg'),
    (11, N'ZR70B4', N'Кирпич', 1, 16.00, 8, 8, 2, 3.00, 0, N'Кирпич рядовой силикатный Павловский завод полнотелый М200 250х120х65 мм 1NF', NULL),
    (12, N'LPDDM4', N'Штукатурка гипсовая', 1, 500.00, 3, 3, 3, 6.00, 38, N'Штукатурка гипсовая Knauf Ротбанд 30 кг', NULL),
    (13, N'LQ48MW', N'Штукатурка гипсовая', 1, 462.00, 9, 9, 3, 6.00, 33, N'Штукатурка гипсовая Knauf МП-75 машинная 30 кг', NULL),
    (14, N'O43COU', N'Шпаклевка', 1, 750.00, 6, 6, 3, 1.00, 16, N'Шпаклевка полимерная Weber.vetonit LR + для сухих помещений белая 20 кг', NULL),
    (15, N'M26EXW', N'Клей для плитки, керамогранита и камня', 1, 340.00, 3, 3, 3, 8.00, 0, N'Клей для плитки, керамогранита и камня Крепс Усиленный серый (класс С1) 25 кг', NULL),
    (16, N'K0YACK', N'Смесь цементно-песчаная', 1, 160.00, 4, 4, 3, 8.00, 19, N'Смесь цементно-песчаная (ЦПС) 300 по ТУ MixMaster Универсал 25 кг', NULL),
    (17, N'ASPXSG', N'Ровнитель', 1, 711.00, 9, 9, 3, 10.00, 20, N'Ровнитель (наливной пол) финишный Weber.vetonit 4100 самовыравнивающийся высокопрочный 20 кг', NULL),
    (18, N'ZKQ5FF', N'Лезвие для ножа', 1, 65.00, 10, 10, 4, 6.00, 6, N'Лезвие для ножа Hesler 18 мм прямое (10 шт.)', NULL),
    (19, N'4WZEOT', N'Лезвие для ножа', 1, 110.00, 11, 11, 4, 6.00, 17, N'Лезвие для ножа Armero 18 мм прямое (10 шт.)', NULL),
    (20, N'4JR1HN', N'Шпатель', 1, 26.00, 10, 10, 4, 6.00, 7, N'Шпатель малярный 100 мм с пластиковой ручкой', NULL),
    (21, N'Z3XFSP', N'Нож строительный', 1, 63.00, 10, 10, 4, 8.00, 5, N'Нож строительный Hesler 18 мм с ломающимся лезвием пластиковый корпус', NULL),
    (22, N'I6MH89', N'Валик', 1, 326.00, 12, 12, 4, 12.00, 3, N'Валик Wenzo Roma полиакрил 250 мм ворс 18 мм для красок грунтов и антисептиков на водной основе с рукояткой', NULL),
    (23, N'83M5ME', N'Кисть', 1, 122.00, 11, 11, 4, 9.00, 26, N'Кисть плоская смешанная щетина 100х12 мм для красок и антисептиков на водной основе', NULL),
    (24, N'61PGH3', N'Очки защитные', 1, 184.00, 13, 13, 5, 6.00, 25, N'Очки защитные Delta Plus KILIMANDJARO (KILIMGRIN) открытые с прозрачными линзами', NULL),
    (25, N'GN6ICZ', N'Каска защитная', 1, 154.00, 14, 14, 5, 15.00, 8, N'Каска защитная Исток (КАС001О) оранжевая', NULL),
    (26, N'Z3LO0U', N'Очки защитные', 1, 228.00, 15, 15, 5, 9.00, 11, N'Очки защитные Delta Plus RUIZ (RUIZ1VI) закрытые с прозрачными линзами', NULL),
    (27, N'QHNOKR', N'Маска защитная', 1, 251.00, 14, 14, 5, 2.00, 22, N'Маска защитная Исток (ЩИТ001) ударопрочная и термостойкая', NULL),
    (28, N'EQ6RKO', N'Подшлемник', 1, 36.00, 16, 16, 5, 17.00, 22, N'Подшлемник для каски одноразовый', NULL),
    (29, N'81F1WG', N'Каска защитная', 1, 1500.00, 17, 17, 5, 2.00, 13, N'Каска защитная Delta Plus BASEBALL DIAMOND V UP (DIAM5UPBCFLBS) белая', NULL),
    (30, N'0YGHZ7', N'Очки защитные', 1, 700.00, 16, 16, 5, 9.00, 36, N'Очки защитные Husqvarna Clear (5449638-01) открытые с прозрачными линзами', NULL);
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
    (6, 11, 1),
    (6, 12, 1),
    (7, 13, 10),
    (7, 14, 10),
    (8, 15, 5),
    (8, 16, 4),
    (9, 17, 5),
    (9, 18, 1),
    (10, 19, 5),
    (10, 20, 5);
GO

-- ===================== ПРОВЕРОЧНЫЕ ЗАПРОСЫ =====================
/*
SELECT COUNT(*) AS Products   FROM dbo.Products;
SELECT COUNT(*) AS Users      FROM dbo.Users;
SELECT COUNT(*) AS Orders     FROM dbo.Orders;
SELECT COUNT(*) AS OrderItems FROM dbo.OrderItems;
SELECT COUNT(*) AS Pickups    FROM dbo.PickupPoints;
*/

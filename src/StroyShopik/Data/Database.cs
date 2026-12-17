using System.Data;
using Microsoft.Data.SqlClient;
using StroyShopik.Models;
using StroyShopik.Services;

namespace StroyShopik.Data;

/// <summary>Доступ к базе данных StroyShopikDb (Microsoft SQL Server).</summary>
public static class Database
{
    /// <summary>
    /// Открывает подключение к БД.
    /// </summary>
    /// <returns>Открытое подключение.</returns>
    private static SqlConnection OpenConnection()
    {
        var connection = new SqlConnection(AppConfig.ConnectionString);
        connection.Open();
        return connection;
    }

    /// <summary>
    /// Создаёт параметр запроса; null заменяется на DBNull.
    /// </summary>
    /// <param name="name">Имя параметра, например @id.</param>
    /// <param name="value">Значение; null заменяется на DBNull.</param>
    /// <returns>Параметр SQL-запроса.</returns>
    private static SqlParameter Param(string name, object value)
    {
        return new SqlParameter(name, value ?? DBNull.Value);
    }

    /// <summary>
    /// Создаёт десятичный параметр с явной точностью и масштабом (чтобы не терялись сотые доли).
    /// </summary>
    /// <param name="name">Имя параметра, например @price.</param>
    /// <param name="value">Десятичное значение.</param>
    /// <param name="precision">Общее число значащих цифр.</param>
    /// <param name="scale">Число знаков после запятой.</param>
    /// <returns>Параметр SQL-запроса.</returns>
    private static SqlParameter MoneyParam(string name, decimal value, byte precision, byte scale)
    {
        return new SqlParameter(name, SqlDbType.Decimal) { Precision = precision, Scale = scale, Value = value };
    }

    /// <summary>
    /// Читает строковый столбец; значение NULL возвращает как null.
    /// </summary>
    /// <param name="reader">Читатель результата запроса.</param>
    /// <param name="column">Имя столбца.</param>
    /// <returns>Строка или null.</returns>
    private static string ReadString(SqlDataReader reader, string column)
    {
        int ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
    }

    /// <summary>
    /// Выполняет SELECT и преобразует каждую строку результата в объект.
    /// </summary>
    /// <typeparam name="T">Тип объекта, получаемого из строки результата.</typeparam>
    /// <param name="sql">Текст SQL-запроса.</param>
    /// <param name="map">Функция преобразования строки результата в объект.</param>
    /// <param name="parameters">Параметры запроса.</param>
    /// <returns>Список объектов, построенных функцией map.</returns>
    private static List<T> Query<T>(string sql, Func<SqlDataReader, T> map, params SqlParameter[] parameters)
    {
        var result = new List<T>();
        using var connection = OpenConnection();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(map(reader));
        }

        return result;
    }

    /// <summary>
    /// Выполняет запрос и возвращает первое значение результата.
    /// </summary>
    /// <param name="sql">Текст SQL-запроса.</param>
    /// <param name="parameters">Параметры запроса.</param>
    /// <returns>Значение первой ячейки или null.</returns>
    private static object Scalar(string sql, params SqlParameter[] parameters)
    {
        using var connection = OpenConnection();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        return command.ExecuteScalar();
    }

    /// <summary>
    /// Выполняет запрос без результата (INSERT, UPDATE, DELETE).
    /// </summary>
    /// <param name="sql">Текст SQL-запроса.</param>
    /// <param name="parameters">Параметры запроса.</param>
    private static void Execute(string sql, params SqlParameter[] parameters)
    {
        using var connection = OpenConnection();
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        command.ExecuteNonQuery();
    }

    // ------------------------------------------------------------ авторизация

    /// <summary>
    /// Ищет пользователя по логину и паролю (пароль чувствителен к регистру).
    /// </summary>
    /// <param name="login">Логин пользователя.</param>
    /// <param name="password">Пароль пользователя.</param>
    /// <returns>Пользователь или null, если учётные данные неверны.</returns>
    public static UserAccount GetUser(string login, string password)
    {
        const string sql = @"
            SELECT u.UserId, r.RoleName, u.LastName, u.FirstName, u.Patronymic
            FROM dbo.Users u
            JOIN dbo.Roles r ON r.RoleId = u.RoleId
            WHERE u.Login = @login
              AND u.[Password] COLLATE Cyrillic_General_CS_AS = @password";

        var users = Query(sql, reader => new UserAccount
        {
            UserId = reader.GetInt32(0),
            RoleName = reader.GetString(1),
            LastName = reader.GetString(2),
            FirstName = reader.GetString(3),
            Patronymic = ReadString(reader, "Patronymic")
        }, Param("@login", login), Param("@password", password));

        return users.FirstOrDefault();
    }

    // ------------------------------------------------------------ справочники

    /// <summary>
    /// Читает справочник: первый столбец — Id, второй — название.
    /// </summary>
    /// <param name="sql">Текст SQL-запроса.</param>
    /// <returns>Элементы справочника.</returns>
    private static List<LookupItem> GetLookup(string sql)
    {
        return Query(sql, reader => new LookupItem { Id = reader.GetInt32(0), Name = reader.GetString(1) });
    }

    /// <summary>
    /// Возвращает категории товаров.
    /// </summary>
    /// <returns>Список категорий.</returns>
    public static List<LookupItem> GetCategories()
    {
        return GetLookup("SELECT CategoryId, CategoryName FROM dbo.Categories ORDER BY CategoryName");
    }

    /// <summary>
    /// Возвращает поставщиков.
    /// </summary>
    /// <returns>Список поставщиков.</returns>
    public static List<LookupItem> GetSuppliers()
    {
        return GetLookup("SELECT SupplierId, SupplierName FROM dbo.Suppliers ORDER BY SupplierName");
    }

    /// <summary>
    /// Возвращает производителей.
    /// </summary>
    /// <returns>Список производителей.</returns>
    public static List<LookupItem> GetManufacturers()
    {
        return GetLookup("SELECT ManufacturerId, ManufacturerName FROM dbo.Manufacturers ORDER BY ManufacturerName");
    }

    /// <summary>
    /// Возвращает единицы измерения.
    /// </summary>
    /// <returns>Список единиц измерения.</returns>
    public static List<LookupItem> GetUnits()
    {
        return GetLookup("SELECT UnitId, UnitName FROM dbo.Units ORDER BY UnitName");
    }

    /// <summary>
    /// Возвращает статусы заказов.
    /// </summary>
    /// <returns>Список статусов.</returns>
    public static List<LookupItem> GetOrderStatuses()
    {
        return GetLookup("SELECT StatusId, StatusName FROM dbo.OrderStatuses ORDER BY StatusId");
    }

    /// <summary>
    /// Пункты выдачи; в Name — полный адрес одной строкой.
    /// </summary>
    /// <returns>Список пунктов выдачи (Name — полный адрес).</returns>
    public static List<LookupItem> GetPickupPoints()
    {
        const string sql = @"
            SELECT PickupPointId,
                   CONCAT(PostalCode, N', г. ', City, N', ', Street, CASE WHEN House IS NULL THEN N'' ELSE CONCAT(N', ', House) END)
            FROM dbo.PickupPoints
            ORDER BY PickupPointId";
        return GetLookup(sql);
    }

    /// <summary>
    /// Пользователи, на которых может быть оформлен заказ (ФИО и роль).
    /// </summary>
    /// <returns>Список пользователей для выбора в форме заказа.</returns>
    public static List<LookupItem> GetOrderClients()
    {
        const string sql = @"
            SELECT u.UserId,
                   CONCAT(u.LastName, N' ', u.FirstName, CASE WHEN u.Patronymic IS NULL THEN N'' ELSE CONCAT(N' ', u.Patronymic) END, N' (', r.RoleName, N')')
            FROM dbo.Users u
            JOIN dbo.Roles r ON r.RoleId = u.RoleId
            ORDER BY u.LastName, u.FirstName";
        return GetLookup(sql);
    }

    /// <summary>
    /// Возвращает Id производителя с таким названием; при отсутствии создаёт запись.
    /// </summary>
    /// <param name="name">Название производителя.</param>
    /// <returns>Идентификатор производителя.</returns>
    public static int GetOrCreateManufacturer(string name)
    {
        return GetOrCreate("Manufacturers", "ManufacturerId", "ManufacturerName", name);
    }

    /// <summary>
    /// Возвращает Id поставщика с таким названием; при отсутствии создаёт запись.
    /// </summary>
    /// <param name="name">Название поставщика.</param>
    /// <returns>Идентификатор поставщика.</returns>
    public static int GetOrCreateSupplier(string name)
    {
        return GetOrCreate("Suppliers", "SupplierId", "SupplierName", name);
    }

    /// <summary>
    /// Возвращает Id единицы измерения с таким названием; при отсутствии создаёт запись.
    /// </summary>
    /// <param name="name">Название единицы измерения.</param>
    /// <returns>Идентификатор единицы измерения.</returns>
    public static int GetOrCreateUnit(string name)
    {
        return GetOrCreate("Units", "UnitId", "UnitName", name);
    }

    // Имена таблиц и столбцов передаются только из кода выше (не от пользователя)
    /// <summary>
    /// Возвращает Id записи справочника по названию, создавая её при отсутствии.
    /// </summary>
    /// <param name="table">Имя таблицы справочника.</param>
    /// <param name="idColumn">Имя столбца идентификатора.</param>
    /// <param name="nameColumn">Имя столбца названия.</param>
    /// <param name="name">Название записи справочника.</param>
    /// <returns>Идентификатор записи.</returns>
    private static int GetOrCreate(string table, string idColumn, string nameColumn, string name)
    {
        object existing = Scalar($"SELECT {idColumn} FROM dbo.{table} WHERE {nameColumn} = @name", Param("@name", name));
        if (existing != null)
        {
            return Convert.ToInt32(existing);
        }

        object created = Scalar($"INSERT INTO dbo.{table} ({nameColumn}) OUTPUT INSERTED.{idColumn} VALUES (@name)",
            Param("@name", name));
        return Convert.ToInt32(created);
    }

    // ------------------------------------------------------------ товары

    /// <summary>
    /// Загружает все товары вместе со значениями справочников.
    /// </summary>
    /// <returns>Список всех товаров.</returns>
    public static List<Product> GetProducts()
    {
        const string sql = @"
            SELECT p.ProductId, p.Article, p.Name, p.UnitId, un.UnitName, p.Price,
                   p.SupplierId, s.SupplierName, p.ManufacturerId, m.ManufacturerName,
                   p.CategoryId, c.CategoryName, p.DiscountPercent, p.StockQuantity,
                   p.Description, p.PhotoPath
            FROM dbo.Products p
            JOIN dbo.Units un ON un.UnitId = p.UnitId
            JOIN dbo.Suppliers s ON s.SupplierId = p.SupplierId
            JOIN dbo.Manufacturers m ON m.ManufacturerId = p.ManufacturerId
            JOIN dbo.Categories c ON c.CategoryId = p.CategoryId
            ORDER BY p.ProductId";

        var stopwatch = DebugLog.StartTimer();
        var products = Query(sql, reader => new Product
        {
            ProductId = reader.GetInt32(0),
            Article = reader.GetString(1),
            Name = reader.GetString(2),
            UnitId = reader.GetInt32(3),
            UnitName = reader.GetString(4),
            Price = reader.GetDecimal(5),
            SupplierId = reader.GetInt32(6),
            SupplierName = reader.GetString(7),
            ManufacturerId = reader.GetInt32(8),
            ManufacturerName = reader.GetString(9),
            CategoryId = reader.GetInt32(10),
            CategoryName = reader.GetString(11),
            DiscountPercent = reader.GetDecimal(12),
            StockQuantity = reader.GetInt32(13),
            Description = ReadString(reader, "Description"),
            PhotoPath = ReadString(reader, "PhotoPath")
        });
        DebugLog.StopTimer(stopwatch, $"Загружено товаров: {products.Count}");
        return products;
    }

    /// <summary>
    /// Артикулы всех товаров (Id и артикул) — для проверки состава заказа.
    /// </summary>
    /// <returns>Список пар «Id товара — артикул».</returns>
    public static List<LookupItem> GetProductArticles()
    {
        return GetLookup("SELECT ProductId, Article FROM dbo.Products");
    }

    /// <summary>
    /// Добавляет товар (ProductId = 0) или обновляет существующий.
    /// </summary>
    /// <param name="product">Товар.</param>
    /// <returns>Идентификатор сохранённого товара.</returns>
    public static int SaveProduct(Product product)
    {
        var parameters = new List<SqlParameter>
        {
            Param("@article", product.Article),
            Param("@name", product.Name),
            Param("@unitId", product.UnitId),
            MoneyParam("@price", product.Price, 10, 2),
            Param("@supplierId", product.SupplierId),
            Param("@manufacturerId", product.ManufacturerId),
            Param("@categoryId", product.CategoryId),
            MoneyParam("@discount", product.DiscountPercent, 5, 2),
            Param("@stock", product.StockQuantity),
            Param("@description", product.Description),
            Param("@photoPath", product.PhotoPath)
        };

        if (product.ProductId == 0)
        {
            const string insertSql = @"
                INSERT INTO dbo.Products (Article, Name, UnitId, Price, SupplierId, ManufacturerId, CategoryId,
                                          DiscountPercent, StockQuantity, Description, PhotoPath)
                OUTPUT INSERTED.ProductId
                VALUES (@article, @name, @unitId, @price, @supplierId, @manufacturerId, @categoryId,
                        @discount, @stock, @description, @photoPath)";
            return Convert.ToInt32(Scalar(insertSql, parameters.ToArray()));
        }

        const string updateSql = @"
            UPDATE dbo.Products
            SET Article = @article, Name = @name, UnitId = @unitId, Price = @price, SupplierId = @supplierId,
                ManufacturerId = @manufacturerId, CategoryId = @categoryId, DiscountPercent = @discount,
                StockQuantity = @stock, Description = @description, PhotoPath = @photoPath
            WHERE ProductId = @id";
        parameters.Add(Param("@id", product.ProductId));
        Execute(updateSql, parameters.ToArray());
        return product.ProductId;
    }

    /// <summary>
    /// Есть ли товар в составе каких-либо заказов (тогда удалять его нельзя).
    /// </summary>
    /// <param name="productId">Идентификатор товара.</param>
    /// <returns>true, если товар есть хотя бы в одном заказе.</returns>
    public static bool IsProductInOrders(int productId)
    {
        object count = Scalar("SELECT COUNT(*) FROM dbo.OrderItems WHERE ProductId = @id", Param("@id", productId));
        return Convert.ToInt32(count) > 0;
    }

    /// <summary>
    /// Удаляет товар из БД.
    /// </summary>
    /// <param name="productId">Идентификатор товара.</param>
    public static void DeleteProduct(int productId)
    {
        Execute("DELETE FROM dbo.Products WHERE ProductId = @id", Param("@id", productId));
    }

    // ------------------------------------------------------------ заказы

    /// <summary>
    /// Загружает заказы вместе с составом.
    /// </summary>
    /// <returns>Список заказов с составом.</returns>
    public static List<Order> GetOrders()
    {
        const string ordersSql = @"
            SELECT o.OrderId, o.UserId,
                   CONCAT(u.LastName, N' ', u.FirstName, CASE WHEN u.Patronymic IS NULL THEN N'' ELSE CONCAT(N' ', u.Patronymic) END) AS ClientName,
                   o.StatusId, st.StatusName, o.PickupPointId,
                   CONCAT(pp.PostalCode, N', г. ', pp.City, N', ', pp.Street,
                          CASE WHEN pp.House IS NULL THEN N'' ELSE CONCAT(N', ', pp.House) END) AS Address,
                   o.OrderDate, o.DeliveryDate, o.ReceiveCode
            FROM dbo.Orders o
            JOIN dbo.Users u ON u.UserId = o.UserId
            JOIN dbo.OrderStatuses st ON st.StatusId = o.StatusId
            JOIN dbo.PickupPoints pp ON pp.PickupPointId = o.PickupPointId
            ORDER BY o.OrderId";

        var orders = Query(ordersSql, reader => new Order
        {
            OrderId = reader.GetInt32(0),
            ClientId = reader.GetInt32(1),
            ClientName = reader.GetString(2),
            StatusId = reader.GetInt32(3),
            StatusName = reader.GetString(4),
            PickupPointId = reader.GetInt32(5),
            PickupAddress = reader.GetString(6),
            OrderDate = reader.GetDateTime(7),
            DeliveryDate = reader.GetDateTime(8),
            ReceiveCode = reader.GetInt32(9)
        });

        const string itemsSql = @"
            SELECT oi.OrderId, oi.ProductId, p.Article, oi.Quantity
            FROM dbo.OrderItems oi
            JOIN dbo.Products p ON p.ProductId = oi.ProductId
            ORDER BY oi.OrderId, oi.ProductId";

        var lines = Query(itemsSql, reader => new
        {
            OrderId = reader.GetInt32(0),
            Line = new OrderLine
            {
                ProductId = reader.GetInt32(1),
                Article = reader.GetString(2),
                Quantity = reader.GetInt32(3)
            }
        });

        foreach (var order in orders)
        {
            order.Lines = lines.Where(item => item.OrderId == order.OrderId).Select(item => item.Line).ToList();
        }

        return orders;
    }

    /// <summary>
    /// Добавляет заказ (OrderId = 0) или обновляет существующий вместе с составом — одной транзакцией.
    /// </summary>
    /// <param name="order">Заказ.</param>
    public static void SaveOrder(Order order)
    {
        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();
        try
        {
            SqlCommand CreateCommand(string sql)
            {
                return new SqlCommand(sql, connection, transaction);
            }

            if (order.OrderId == 0)
            {
                // Код получения нового заказа — следующий после максимального
                using var codeCommand = CreateCommand("SELECT ISNULL(MAX(ReceiveCode), 900) + 1 FROM dbo.Orders");
                order.ReceiveCode = Convert.ToInt32(codeCommand.ExecuteScalar());

                using var insertCommand = CreateCommand(@"
                    INSERT INTO dbo.Orders (UserId, StatusId, PickupPointId, OrderDate, DeliveryDate, ReceiveCode)
                    OUTPUT INSERTED.OrderId
                    VALUES (@userId, @statusId, @pickupId, @orderDate, @deliveryDate, @code)");
                AddOrderParameters(insertCommand, order);
                order.OrderId = Convert.ToInt32(insertCommand.ExecuteScalar());
            }
            else
            {
                using var updateCommand = CreateCommand(@"
                    UPDATE dbo.Orders
                    SET UserId = @userId, StatusId = @statusId, PickupPointId = @pickupId,
                        OrderDate = @orderDate, DeliveryDate = @deliveryDate
                    WHERE OrderId = @id");
                AddOrderParameters(updateCommand, order);
                updateCommand.Parameters.Add(Param("@id", order.OrderId));
                updateCommand.ExecuteNonQuery();

                using var clearCommand = CreateCommand("DELETE FROM dbo.OrderItems WHERE OrderId = @id");
                clearCommand.Parameters.Add(Param("@id", order.OrderId));
                clearCommand.ExecuteNonQuery();
            }

            foreach (var line in order.Lines)
            {
                using var itemCommand = CreateCommand(
                    "INSERT INTO dbo.OrderItems (OrderId, ProductId, Quantity) VALUES (@orderId, @productId, @quantity)");
                itemCommand.Parameters.Add(Param("@orderId", order.OrderId));
                itemCommand.Parameters.Add(Param("@productId", line.ProductId));
                itemCommand.Parameters.Add(Param("@quantity", line.Quantity));
                itemCommand.ExecuteNonQuery();
            }

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    /// <summary>
    /// Добавляет в команду параметры заказа.
    /// </summary>
    /// <param name="command">SQL-команда.</param>
    /// <param name="order">Заказ.</param>
    private static void AddOrderParameters(SqlCommand command, Order order)
    {
        command.Parameters.Add(Param("@userId", order.ClientId));
        command.Parameters.Add(Param("@statusId", order.StatusId));
        command.Parameters.Add(Param("@pickupId", order.PickupPointId));
        command.Parameters.Add(new SqlParameter("@orderDate", SqlDbType.Date) { Value = order.OrderDate.Date });
        command.Parameters.Add(new SqlParameter("@deliveryDate", SqlDbType.Date) { Value = order.DeliveryDate.Date });
        command.Parameters.Add(Param("@code", order.ReceiveCode));
    }

    /// <summary>
    /// Удаляет заказ; его состав удаляется каскадно.
    /// </summary>
    /// <param name="orderId">Номер заказа.</param>
    public static void DeleteOrder(int orderId)
    {
        Execute("DELETE FROM dbo.Orders WHERE OrderId = @id", Param("@id", orderId));
    }
}

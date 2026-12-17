using System.Globalization;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using StroyShopik.Services;

namespace StroyShopik.Models;

/// <summary>Элемент справочника (категория, поставщик, статус и т.п.).</summary>
public class LookupItem
{
    /// <summary>
    /// Идентификатор записи справочника.
    /// </summary>
    public int Id { get; set; }
    /// <summary>
    /// Наименование.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Возвращает название элемента — так он отображается в выпадающих списках.
    /// </summary>
    /// <returns>Название элемента.</returns>
    public override string ToString()
    {
        return Name;
    }
}

/// <summary>Авторизованный пользователь.</summary>
public class UserAccount
{
    /// <summary>
    /// Идентификатор пользователя.
    /// </summary>
    public int UserId { get; set; }
    /// <summary>
    /// Название роли пользователя.
    /// </summary>
    public string RoleName { get; set; }
    /// <summary>
    /// Фамилия.
    /// </summary>
    public string LastName { get; set; }
    /// <summary>
    /// Имя.
    /// </summary>
    public string FirstName { get; set; }
    /// <summary>
    /// Отчество (может отсутствовать).
    /// </summary>
    public string Patronymic { get; set; }

    /// <summary>ФИО для отображения в правом верхнем углу окна.</summary>
    public string FullName
    {
        get
        {
            var parts = new[] { LastName, FirstName, Patronymic };
            return string.Join(" ", parts.Where(part => !string.IsNullOrWhiteSpace(part)));
        }
    }
}

/// <summary>Товар со значениями справочников и свойствами для отображения.</summary>
public class Product
{
    /// <summary>
    /// Русская культура для форматирования чисел.
    /// </summary>
    private static readonly CultureInfo RuCulture = new CultureInfo("ru-RU");

    /// <summary>
    /// Идентификатор товара.
    /// </summary>
    public int ProductId { get; set; }
    /// <summary>
    /// Артикул.
    /// </summary>
    public string Article { get; set; }
    /// <summary>
    /// Наименование.
    /// </summary>
    public string Name { get; set; }
    /// <summary>
    /// Идентификатор единицы измерения.
    /// </summary>
    public int UnitId { get; set; }
    /// <summary>
    /// Название единицы измерения.
    /// </summary>
    public string UnitName { get; set; }
    /// <summary>
    /// Цена за единицу без учёта скидки.
    /// </summary>
    public decimal Price { get; set; }
    /// <summary>
    /// Идентификатор поставщика.
    /// </summary>
    public int SupplierId { get; set; }
    /// <summary>
    /// Название поставщика.
    /// </summary>
    public string SupplierName { get; set; }
    /// <summary>
    /// Идентификатор производителя.
    /// </summary>
    public int ManufacturerId { get; set; }
    /// <summary>
    /// Название производителя.
    /// </summary>
    public string ManufacturerName { get; set; }
    /// <summary>
    /// Идентификатор категории.
    /// </summary>
    public int CategoryId { get; set; }
    /// <summary>
    /// Название категории.
    /// </summary>
    public string CategoryName { get; set; }
    /// <summary>
    /// Действующая скидка, %.
    /// </summary>
    public decimal DiscountPercent { get; set; }
    /// <summary>
    /// Количество на складе.
    /// </summary>
    public int StockQuantity { get; set; }
    /// <summary>
    /// Описание товара.
    /// </summary>
    public string Description { get; set; }
    /// <summary>
    /// Относительный путь к файлу фото; null — фото нет.
    /// </summary>
    public string PhotoPath { get; set; }

    /// <summary>
    /// Показывать ли кнопку удаления в карточке (только администратору).
    /// </summary>
    public bool ShowDeleteButton { get; set; }

    /// <summary>
    /// Первая строка карточки: «категория | наименование».
    /// </summary>
    public string TitleLine => $"{CategoryName} | {Name}";
    /// <summary>
    /// Строка карточки с описанием товара.
    /// </summary>
    public string DescriptionLine => $"Описание товара: {Description}";
    /// <summary>
    /// Строка карточки с производителем.
    /// </summary>
    public string ManufacturerLine => $"Производитель: {ManufacturerName}";
    /// <summary>
    /// Строка карточки с поставщиком.
    /// </summary>
    public string SupplierLine => $"Поставщик: {SupplierName}";
    /// <summary>
    /// Строка карточки с единицей измерения.
    /// </summary>
    public string UnitLine => $"Единица измерения: {UnitName}";
    /// <summary>
    /// Строка карточки с остатком на складе.
    /// </summary>
    public string StockLine => $"Количество на складе: {StockQuantity}";

    /// <summary>
    /// Есть ли у товара действующая скидка.
    /// </summary>
    public bool HasDiscount => DiscountPercent > 0;
    /// <summary>
    /// Нет ли у товара скидки.
    /// </summary>
    public bool HasNoDiscount => DiscountPercent <= 0;

    /// <summary>
    /// Итоговая цена с учётом действующей скидки.
    /// </summary>
    public decimal FinalPrice => Math.Round(Price * (1 - DiscountPercent / 100m), 2);

    /// <summary>
    /// Цена без скидки в виде текста (формат «1 234,50»).
    /// </summary>
    public string PriceText => Price.ToString("N2", RuCulture);
    /// <summary>
    /// Итоговая цена со скидкой в виде текста.
    /// </summary>
    public string FinalPriceText => FinalPrice.ToString("N2", RuCulture);
    /// <summary>
    /// Размер скидки в виде текста, например «15%».
    /// </summary>
    public string DiscountText => DiscountPercent.ToString("0.##", RuCulture) + "%";

    /// <summary>
    /// Фон строки: нет на складе — приоритетнее, затем скидка выше порога, иначе белый.
    /// </summary>
    public Brush RowBrush
    {
        get
        {
            if (StockQuantity <= 0)
            {
                return AppConfig.OutOfStockBrush;
            }

            if (DiscountPercent > AppConfig.DiscountHighlightThreshold)
            {
                return AppConfig.HighDiscountBrush;
            }

            return Brushes.White;
        }
    }

    /// <summary>
    /// Фото товара или картинка-заглушка, если фото нет.
    /// </summary>
    public BitmapImage PhotoImage => ImageService.LoadProductImage(PhotoPath);

    /// <summary>Все текстовые поля одной строкой — для поиска по нескольким атрибутам.</summary>
    public string SearchText
    {
        get
        {
            var fields = new[] { Article, Name, CategoryName, Description, ManufacturerName, SupplierName, UnitName };
            return string.Join("\n", fields.Where(field => !string.IsNullOrEmpty(field)));
        }
    }
}

/// <summary>Строка состава заказа: товар и количество.</summary>
public class OrderLine
{
    /// <summary>
    /// Идентификатор товара.
    /// </summary>
    public int ProductId { get; set; }
    /// <summary>
    /// Артикул.
    /// </summary>
    public string Article { get; set; }
    /// <summary>
    /// Количество товара в заказе.
    /// </summary>
    public int Quantity { get; set; }
}

/// <summary>Заказ.</summary>
public class Order
{
    /// <summary>
    /// Номер заказа.
    /// </summary>
    public int OrderId { get; set; }
    /// <summary>
    /// Идентификатор пользователя, на которого оформлен заказ.
    /// </summary>
    public int ClientId { get; set; }
    /// <summary>
    /// ФИО клиента.
    /// </summary>
    public string ClientName { get; set; }
    /// <summary>
    /// Идентификатор статуса заказа.
    /// </summary>
    public int StatusId { get; set; }
    /// <summary>
    /// Название статуса заказа.
    /// </summary>
    public string StatusName { get; set; }
    /// <summary>
    /// Идентификатор пункта выдачи.
    /// </summary>
    public int PickupPointId { get; set; }
    /// <summary>
    /// Полный адрес пункта выдачи.
    /// </summary>
    public string PickupAddress { get; set; }
    /// <summary>
    /// Дата оформления заказа.
    /// </summary>
    public DateTime OrderDate { get; set; }
    /// <summary>
    /// Дата выдачи (доставки) заказа.
    /// </summary>
    public DateTime DeliveryDate { get; set; }
    /// <summary>
    /// Код получения заказа.
    /// </summary>
    public int ReceiveCode { get; set; }
    /// <summary>
    /// Состав заказа (товары и количества).
    /// </summary>
    public List<OrderLine> Lines { get; set; } = new List<OrderLine>();

    /// <summary>
    /// Показывать ли кнопку удаления в карточке (только администратору).
    /// </summary>
    public bool ShowDeleteButton { get; set; }

    /// <summary>
    /// Состав заказа в формате «артикул, количество, артикул, количество».
    /// </summary>
    public string ArticleText => string.Join(", ", Lines.Select(line => $"{line.Article}, {line.Quantity}"));

    /// <summary>
    /// Заголовок карточки заказа с составом.
    /// </summary>
    public string ArticleHeader => $"Артикул заказа: {ArticleText}";
    /// <summary>
    /// Строка карточки со статусом заказа.
    /// </summary>
    public string StatusLine => $"Статус заказа: {StatusName}";
    /// <summary>
    /// Строка карточки с адресом пункта выдачи.
    /// </summary>
    public string AddressLine => $"Адрес пункта выдачи: {PickupAddress}";
    /// <summary>
    /// Строка карточки с датой заказа.
    /// </summary>
    public string OrderDateLine => $"Дата заказа: {OrderDate:dd.MM.yyyy}";
    /// <summary>
    /// Текст с датой доставки для правой части карточки.
    /// </summary>
    public string DeliveryDateText => $"Дата доставки: {DeliveryDate:dd.MM.yyyy}";
}

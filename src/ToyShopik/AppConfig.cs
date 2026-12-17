using System.Windows.Media;

namespace ToyShopik;

/// <summary>Настройки приложения и параметры предметной области «продажа игрушек».</summary>
public static class AppConfig
{
    /// <summary>
    /// Строка подключения к SQL Server. При необходимости измените имя сервера.
    /// </summary>
    public const string ConnectionString =
       "Server=bd-kip.fa.ru;Database=ToyShopikDb;User ID=sa;Password=1qaz!QAZ;Encrypt=True;TrustServerCertificate=True;"
;

    /// <summary>
    /// Скидка, выше которой строка товара подсвечивается (строго больше, %).
    /// </summary>
    public const decimal DiscountHighlightThreshold = 17m;

    /// <summary>
    /// Максимальные размеры изображения товара, пиксели.
    /// </summary>
    public const int ImageMaxWidth = 300;
    /// <summary>
    /// Максимальная высота изображения товара, px.
    /// </summary>
    public const int ImageMaxHeight = 200;

    /// <summary>
    /// Папка изображений товаров рядом с исполняемым файлом.
    /// </summary>
    public const string ProductImagesFolder = "Images\\Products";

    /// <summary>
    /// Первый элемент выпадающего списка фильтра (сбрасывает фильтр).
    /// </summary>
    public const string FilterAllText = "Все поставщики";

    /// <summary>
    /// Отображаемое имя гостя.
    /// </summary>
    public const string GuestName = "Гость";
    /// <summary>
    /// Название роли администратора в БД.
    /// </summary>
    public const string RoleAdministrator = "Администратор";
    /// <summary>
    /// Название роли менеджера в БД.
    /// </summary>
    public const string RoleManager = "Менеджер";
    /// <summary>
    /// Название роли авторизированного клиента в БД.
    /// </summary>
    public const string RoleClient = "Авторизированный клиент";

    /// <summary>
    /// Фон строки при скидке выше порога (#FFDEAD).
    /// </summary>
    public static readonly Brush HighDiscountBrush = CreateBrush("#FFDEAD");

    /// <summary>
    /// Фон строки, если товара нет на складе (голубой).
    /// </summary>
    public static readonly Brush OutOfStockBrush = CreateBrush("#ADD8E6");

    /// <summary>
    /// Создаёт неизменяемую кисть по HEX-коду цвета.
    /// </summary>
    /// <param name="hexColor">Цвет в формате #RRGGBB.</param>
    /// <returns>Замороженная кисть.</returns>
    private static Brush CreateBrush(string hexColor)
    {
        var brush = (Brush)new BrushConverter().ConvertFromString(hexColor);
        brush.Freeze();
        return brush;
    }
}

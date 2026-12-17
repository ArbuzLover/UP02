using StroyShopik.Models;

namespace StroyShopik.Services;

/// <summary>Разбор строки состава заказа вида «артикул, количество, артикул, количество».</summary>
public static class OrderParser
{
    /// <summary>
    /// Кириллические буквы, визуально совпадающие с латинскими.
    /// </summary>
    private const string Cyrillic = "АВЕКМНОРСТХУ";
    /// <summary>
    /// Латинские буквы, соответствующие списку Cyrillic.
    /// </summary>
    private const string Latin = "ABEKMHOPCTXY";

    /// <summary>
    /// Приводит артикул к сопоставимому виду: верхний регистр и латиница вместо похожих кириллических букв.
    /// </summary>
    /// <param name="article">Артикул.</param>
    /// <returns>Нормализованный артикул.</returns>
    public static string NormalizeArticle(string article)
    {
        var chars = article.Trim().ToUpperInvariant().ToCharArray();
        for (int i = 0; i < chars.Length; i++)
        {
            int index = Cyrillic.IndexOf(chars[i]);
            if (index >= 0)
            {
                chars[i] = Latin[index];
            }
        }

        return new string(chars);
    }

    /// <summary>
    /// Разбирает текст состава заказа. Все найденные ошибки возвращаются списком.
    /// </summary>
    /// <param name="text">Исходный текст.</param>
    /// <param name="products">Справочник товаров (Id и артикул).</param>
    /// <param name="errors">Список найденных ошибок.</param>
    /// <returns>Список позиций заказа (может быть неполным при наличии ошибок).</returns>
    public static List<OrderLine> Parse(string text, List<LookupItem> products, out List<string> errors)
    {
        errors = new List<string>();
        var lines = new List<OrderLine>();

        string[] tokens = (text ?? string.Empty).Split(new[] { ',', ';' }, StringSplitOptions.TrimEntries);
        tokens = tokens.Where(token => token.Length > 0).ToArray();
        if (tokens.Length == 0)
        {
            errors.Add("Укажите артикулы заказа в формате: артикул, количество, артикул, количество.");
            return lines;
        }

        if (tokens.Length % 2 != 0)
        {
            errors.Add("Состав заказа должен состоять из пар «артикул, количество». Проверьте, что у каждого артикула указано количество.");
            return lines;
        }

        var byArticle = new Dictionary<string, LookupItem>();
        foreach (var product in products)
        {
            byArticle[NormalizeArticle(product.Name)] = product;
        }

        for (int i = 0; i < tokens.Length; i += 2)
        {
            string articleText = tokens[i];
            string quantityText = tokens[i + 1];

            if (!byArticle.TryGetValue(NormalizeArticle(articleText), out LookupItem product))
            {
                errors.Add($"Артикул «{articleText}» не найден в списке товаров.");
                continue;
            }

            if (!int.TryParse(quantityText, out int quantity) || quantity <= 0)
            {
                errors.Add($"Для артикула «{articleText}» указано неверное количество «{quantityText}»: нужно целое число больше нуля.");
                continue;
            }

            if (lines.Any(line => line.ProductId == product.Id))
            {
                errors.Add($"Артикул «{articleText}» указан в заказе дважды. Объедините позиции в одну.");
                continue;
            }

            lines.Add(new OrderLine { ProductId = product.Id, Article = product.Name, Quantity = quantity });
        }

        return lines;
    }
}

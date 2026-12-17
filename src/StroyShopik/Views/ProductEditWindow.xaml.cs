using System.Globalization;
using System.IO;
using System.Windows;
using Microsoft.Data.SqlClient;
using Microsoft.Win32;
using StroyShopik.Data;
using StroyShopik.Models;
using StroyShopik.Services;

namespace StroyShopik.Views;

/// <summary>Форма добавления и редактирования товара (доступна только администратору).</summary>
public partial class ProductEditWindow : Window
{
    /// <summary>
    /// Редактируемый товар (или пустой объект при добавлении).
    /// </summary>
    private readonly Product editedProduct;
    /// <summary>
    /// Признак добавления нового товара.
    /// </summary>
    private readonly bool isNewProduct;
    /// <summary>
    /// Путь к выбранному, но ещё не сохранённому изображению.
    /// </summary>
    private string chosenImagePath;

    /// <summary>
    /// true, пока открыто окно редактирования: второе окно открыть нельзя.
    /// </summary>
    public static bool IsOpen { get; private set; }

    /// <summary>
    /// Создаёт окно и подготавливает его к работе.
    /// </summary>
    /// <param name="product">Редактируемый товар или null — для добавления нового.</param>
    public ProductEditWindow(Product product)
    {
        InitializeComponent();
        IsOpen = true;
        Closed += (sender, args) => IsOpen = false;

        isNewProduct = product == null;
        editedProduct = product ?? new Product();
        HeaderTextBlock.Text = isNewProduct ? "Добавление товара" : "Редактирование товара";
        Title = (isNewProduct ? "Добавление товара" : "Редактирование товара") + " — СтройМатериалы";

        LoadLookups();
        FillForm();
    }

    /// <summary>
    /// Заполняет выпадающие списки из справочников БД.
    /// </summary>
    private void LoadLookups()
    {
        try
        {
            CategoryComboBox.ItemsSource = Database.GetCategories();
            ManufacturerComboBox.ItemsSource = Database.GetManufacturers();
            UnitComboBox.ItemsSource = Database.GetUnits().Select(unit => unit.Name).ToList();
        }
        catch (Exception exception)
        {
            Dialogs.DatabaseError(exception);
        }
    }

    /// <summary>
    /// Загружает значения товара в поля формы.
    /// </summary>
    private void FillForm()
    {
        if (isNewProduct)
        {
            // ID при добавлении не показывается: его назначает БД
            IdLabel.Visibility = Visibility.Collapsed;
            IdTextBox.Visibility = Visibility.Collapsed;
            PhotoImage.Source = ImageService.LoadPlaceholder();
            PriceTextBox.Text = "0";
            StockTextBox.Text = "0";
            DiscountTextBox.Text = "0";
            return;
        }

        IdTextBox.Text = editedProduct.ProductId.ToString();
        ArticleTextBox.Text = editedProduct.Article;
        NameTextBox.Text = editedProduct.Name;
        DescriptionTextBox.Text = editedProduct.Description;
        PriceTextBox.Text = editedProduct.Price.ToString("0.##", CultureInfo.CurrentCulture);
        StockTextBox.Text = editedProduct.StockQuantity.ToString();
        DiscountTextBox.Text = editedProduct.DiscountPercent.ToString("0.##", CultureInfo.CurrentCulture);
        UnitComboBox.Text = editedProduct.UnitName;
        PhotoImage.Source = ImageService.LoadProductImage(editedProduct.PhotoPath);

        CategoryComboBox.SelectedItem = (CategoryComboBox.ItemsSource as List<LookupItem>)
            ?.FirstOrDefault(item => item.Id == editedProduct.CategoryId);
        ManufacturerComboBox.SelectedItem = (ManufacturerComboBox.ItemsSource as List<LookupItem>)
            ?.FirstOrDefault(item => item.Id == editedProduct.ManufacturerId);
        SupplierTextBox.Text = editedProduct.SupplierName;
    }

    /// <summary>
    /// Выбирает файл фото и показывает его в предпросмотре.
    /// </summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Данные события.</param>
    private void ChoosePhotoButtonClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Выбор фотографии товара",
            Filter = "Изображения (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp"
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            // Проверяем, что файл действительно открывается как изображение; в папку он сохранится при сохранении товара
            PhotoImage.Source = ImageService.LoadFromFile(dialog.FileName);
            chosenImagePath = dialog.FileName;
        }
        catch (Exception exception)
        {
            DebugLog.Error("Выбор фото", exception);
            Dialogs.Error("Не удалось открыть выбранный файл как изображение. Выберите файл форматов JPG, PNG или BMP.",
                "Ошибка загрузки изображения");
        }
    }

    /// <summary>
    /// Разбирает десятичное число; допускает запятую и точку как разделитель.
    /// </summary>
    /// <param name="text">Исходный текст.</param>
    /// <param name="value">Значение.</param>
    /// <returns>true, если текст успешно разобран.</returns>
    private static bool TryParseDecimal(string text, out decimal value)
    {
        string normalized = (text ?? string.Empty).Trim().Replace(',', '.');
        return decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
    }

    /// <summary>
    /// Проверяет форму. Возвращает список всех найденных ошибок (пустой — данные верны).
    /// </summary>
    /// <param name="price">Разобранная цена.</param>
    /// <param name="stock">Разобранное количество на складе.</param>
    /// <param name="discount">Разобранная скидка, %.</param>
    /// <returns>Список ошибок ввода; пустой, если данные корректны.</returns>
    private List<string> Validate(out decimal price, out int stock, out decimal discount)
    {
        var errors = new List<string>();
        price = 0;
        stock = 0;
        discount = 0;

        if (string.IsNullOrWhiteSpace(ArticleTextBox.Text))
        {
            errors.Add("Укажите артикул товара.");
        }

        if (string.IsNullOrWhiteSpace(NameTextBox.Text))
        {
            errors.Add("Укажите наименование товара.");
        }

        if (CategoryComboBox.SelectedItem == null)
        {
            errors.Add("Выберите категорию товара из списка.");
        }

        if (ManufacturerComboBox.SelectedItem == null)
        {
            errors.Add("Выберите производителя из списка.");
        }

        if (string.IsNullOrWhiteSpace(SupplierTextBox.Text))
        {
            errors.Add("Укажите поставщика.");
        }

        if (string.IsNullOrWhiteSpace(UnitComboBox.Text))
        {
            errors.Add("Укажите единицу измерения (например, «шт.»).");
        }

        if (!TryParseDecimal(PriceTextBox.Text, out price))
        {
            errors.Add("Цена должна быть числом (например, 199,90).");
        }
        else if (price < 0)
        {
            errors.Add("Цена не может быть отрицательной.");
        }
        else if (Math.Round(price, 2) != price)
        {
            errors.Add("В цене допускается не более двух знаков после запятой (сотые доли).");
        }
        else if (price > 99999999.99m)
        {
            errors.Add("Цена слишком велика: максимум 99 999 999,99.");
        }

        if (!int.TryParse(StockTextBox.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out stock))
        {
            errors.Add("Количество на складе должно быть целым числом.");
        }
        else if (stock < 0)
        {
            errors.Add("Количество на складе не может быть отрицательным.");
        }

        if (!TryParseDecimal(DiscountTextBox.Text, out discount))
        {
            errors.Add("Скидка должна быть числом от 0 до 100.");
        }
        else if (discount < 0 || discount > 100)
        {
            errors.Add("Скидка должна находиться в диапазоне от 0 до 100 процентов.");
        }
        else if (Math.Round(discount, 2) != discount)
        {
            errors.Add("В скидке допускается не более двух знаков после запятой.");
        }

        return errors;
    }

    /// <summary>
    /// Проверяет данные формы и сохраняет товар, при необходимости заменяя фото.
    /// </summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Данные события.</param>
    private void SaveButtonClick(object sender, RoutedEventArgs e)
    {
        List<string> errors = Validate(out decimal price, out int stock, out decimal discount);
        if (errors.Count > 0)
        {
            Dialogs.Error("Данные не сохранены. Исправьте ошибки и повторите сохранение:\n\n• "
                + string.Join("\n• ", errors), "Ошибка ввода данных");
            return;
        }

        string newImagePath = null;
        try
        {
            var product = new Product
            {
                ProductId = isNewProduct ? 0 : editedProduct.ProductId,
                Article = ArticleTextBox.Text.Trim(),
                Name = NameTextBox.Text.Trim(),
                Description = string.IsNullOrWhiteSpace(DescriptionTextBox.Text) ? null : DescriptionTextBox.Text.Trim(),
                CategoryId = ((LookupItem)CategoryComboBox.SelectedItem).Id,
                ManufacturerId = ((LookupItem)ManufacturerComboBox.SelectedItem).Id,
                SupplierId = Database.GetOrCreateSupplier(SupplierTextBox.Text.Trim()),
                UnitId = Database.GetOrCreateUnit(UnitComboBox.Text.Trim()),
                Price = price,
                StockQuantity = stock,
                DiscountPercent = discount,
                PhotoPath = editedProduct.PhotoPath
            };

            // Новое изображение сохраняется в папку приложения (с уменьшением до 300×200)
            if (chosenImagePath != null)
            {
                newImagePath = ImageService.SaveProductImage(chosenImagePath);
                product.PhotoPath = newImagePath;
            }

            Database.SaveProduct(product);

            // При замене фото старый файл удаляется из папки
            if (newImagePath != null && !string.IsNullOrEmpty(editedProduct.PhotoPath))
            {
                ImageService.DeleteProductImage(editedProduct.PhotoPath);
            }

            DebugLog.Info(isNewProduct ? $"Добавлен товар {product.Article}" : $"Изменён товар {product.Article}");
            DialogResult = true;
        }
        catch (SqlException exception) when (exception.Number == 2627 || exception.Number == 2601)
        {
            ImageService.DeleteProductImage(newImagePath);
            Dialogs.Error($"Товар с артикулом «{ArticleTextBox.Text.Trim()}» уже существует. Укажите другой артикул.",
                "Повторяющийся артикул");
        }
        catch (Exception exception)
        {
            // Если запись в БД не удалась, не оставляем в папке лишний файл изображения
            ImageService.DeleteProductImage(newImagePath);
            Dialogs.DatabaseError(exception);
        }
    }

    /// <summary>
    /// Закрывает форму без сохранения.
    /// </summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Данные события.</param>
    private void BackButtonClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}

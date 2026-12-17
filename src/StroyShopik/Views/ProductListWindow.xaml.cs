using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using StroyShopik.Data;
using StroyShopik.Models;
using StroyShopik.Services;

namespace StroyShopik.Views;

/// <summary>Список товаров. Возможности зависят от роли: гость и клиент — только просмотр,
/// менеджер — поиск, сортировка, фильтр и заказы, администратор — ещё добавление, правка и удаление.</summary>
public partial class ProductListWindow : Window
{
    /// <summary>
    /// Все товары, загруженные из БД.
    /// </summary>
    private List<Product> allProducts = new List<Product>();

    // Пока true, изменения элементов управления не запускают пересчёт списка
    /// <summary>
    /// Пока true, изменения элементов управления не пересчитывают список.
    /// </summary>
    private bool suppressEvents = true;

    /// <summary>
    /// Создаёт окно и подготавливает его к работе.
    /// </summary>
    public ProductListWindow()
    {
        InitializeComponent();
        UserNameTextBlock.Text = Session.DisplayName;
        ConfigureForRole();
        FillSortComboBoxes();
        FillFilterComboBox();
        suppressEvents = false;
        LoadProducts();
    }

    /// <summary>
    /// Показывает только те элементы управления, которые доступны роли.
    /// </summary>
    private void ConfigureForRole()
    {
        bool canManage = Session.IsAdministrator || Session.IsManager;
        ToolbarPanel.Visibility = canManage ? Visibility.Visible : Visibility.Collapsed;
        OrdersButton.Visibility = canManage ? Visibility.Visible : Visibility.Collapsed;
        AddProductButton.Visibility = Session.IsAdministrator ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>
    /// Заполняет списки поля и направления сортировки.
    /// </summary>
    private void FillSortComboBoxes()
    {
        SortFieldComboBox.Items.Add("Без сортировки");
        SortFieldComboBox.Items.Add("Количество на складе");
        SortFieldComboBox.Items.Add("Цена");
        SortFieldComboBox.Items.Add("Действующая скидка");
        SortFieldComboBox.SelectedIndex = 0;

        SortDirectionComboBox.Items.Add("По возрастанию");
        SortDirectionComboBox.Items.Add("По убыванию");
        SortDirectionComboBox.SelectedIndex = 0;
    }

    /// <summary>
    /// Заполняет список фильтра; первый элемент сбрасывает фильтр.
    /// </summary>
    private void FillFilterComboBox()
    {
        // Значения фильтра подгружаются из БД в RefreshFilterItems()
        FilterComboBox.Items.Add(AppConfig.FilterAllText);
        FilterComboBox.SelectedIndex = 0;
    }

    /// <summary>
    /// Обновляет список значений фильтра из БД, сохраняя текущий выбор.
    /// </summary>
    private void RefreshFilterItems()
    {
        string previous = FilterComboBox.SelectedItem as string;
        bool wasSuppressed = suppressEvents;
        suppressEvents = true;

        FilterComboBox.Items.Clear();
        FilterComboBox.Items.Add(AppConfig.FilterAllText);
        try
        {
            foreach (LookupItem item in Database.GetManufacturers())
            {
                FilterComboBox.Items.Add(item.Name);
            }
        }
        catch (Exception exception)
        {
            Dialogs.DatabaseError(exception);
        }

        bool previousStillExists = previous != null && FilterComboBox.Items.Contains(previous);
        FilterComboBox.SelectedItem = previousStillExists ? previous : AppConfig.FilterAllText;
        suppressEvents = wasSuppressed;
    }

    /// <summary>
    /// Загружает товары из БД и применяет текущие параметры поиска, сортировки и фильтра.
    /// </summary>
    private void LoadProducts()
    {
        try
        {
            allProducts = Database.GetProducts();
            foreach (Product product in allProducts)
            {
                product.ShowDeleteButton = Session.IsAdministrator;
            }

            RefreshFilterItems();
            ApplyFilters();
        }
        catch (Exception exception)
        {
            Dialogs.DatabaseError(exception);
        }
    }

    /// <summary>
    /// Поиск → фильтр → сортировка. Все условия действуют одновременно.
    /// </summary>
    private void ApplyFilters()
    {
        IEnumerable<Product> query = allProducts;

        // Поиск: каждое слово запроса должно встретиться хотя бы в одном текстовом поле товара
        string[] words = SearchTextBox.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length > 0)
        {
            query = query.Where(product => words.All(word =>
                product.SearchText.Contains(word, StringComparison.CurrentCultureIgnoreCase)));
        }

        // Фильтр по производителю (первый элемент списка сбрасывает фильтр)
        if (FilterComboBox.SelectedIndex > 0 && FilterComboBox.SelectedItem is string selectedManufacturer)
        {
            query = query.Where(product => product.ManufacturerName == selectedManufacturer);
        }

        // Сортировка сохраняется при изменении поиска и фильтра
        Func<Product, decimal> sortKey = null;
        switch (SortFieldComboBox.SelectedIndex)
        {
            case 1:
                sortKey = product => product.StockQuantity;
                break;
            case 2:
                sortKey = product => product.Price;
                break;
            case 3:
                sortKey = product => product.DiscountPercent;
                break;
        }

        if (sortKey != null)
        {
            bool descending = SortDirectionComboBox.SelectedIndex == 1;
            query = descending ? query.OrderByDescending(sortKey) : query.OrderBy(sortKey);
        }

        List<Product> result = query.ToList();
        ProductsListBox.ItemsSource = result;
        EmptyTextBlock.Visibility = result.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        CountTextBlock.Text = $"Показано товаров: {result.Count} из {allProducts.Count}";
    }

    /// <summary>
    /// Пересчитывает список при изменении строки поиска (в реальном времени).
    /// </summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Данные события.</param>
    private void SearchTextBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        if (!suppressEvents)
        {
            ApplyFilters();
        }
    }

    /// <summary>
    /// Пересчитывает список при смене сортировки или фильтра.
    /// </summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Данные события.</param>
    private void SortOrFilterChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!suppressEvents)
        {
            ApplyFilters();
        }
    }

    /// <summary>
    /// Нажатие на карточку открывает форму редактирования (только администратор).
    /// </summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Данные события.</param>
    private void ProductsListBoxPreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!Session.IsAdministrator)
        {
            return;
        }

        var source = e.OriginalSource as DependencyObject;

        // Нажатие на кнопку «Удалить» обрабатывается отдельно
        if (FindAncestor<Button>(source) != null)
        {
            return;
        }

        var item = FindAncestor<ListBoxItem>(source);
        if (item?.DataContext is Product product)
        {
            OpenProductEditor(product);
        }
    }

    /// <summary>
    /// Ищет ближайший родительский элемент заданного типа в визуальном (или логическом) дереве.
    /// </summary>
    /// <typeparam name="T">Тип искомого элемента.</typeparam>
    /// <param name="start">Элемент, с которого начинается подъём по дереву.</param>
    /// <returns>Найденный элемент или null.</returns>
    private static T FindAncestor<T>(DependencyObject start) where T : DependencyObject
    {
        DependencyObject current = start;
        while (current != null)
        {
            if (current is T match)
            {
                return match;
            }

            // Run и другие не-визуальные элементы поднимаются по логическому дереву
            current = current is Visual ? VisualTreeHelper.GetParent(current) : LogicalTreeHelper.GetParent(current);
        }

        return null;
    }

    /// <summary>
    /// Открывает форму добавления товара.
    /// </summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Данные события.</param>
    private void AddProductButtonClick(object sender, RoutedEventArgs e)
    {
        OpenProductEditor(null);
    }

    /// <summary>
    /// Открывает форму добавления (product = null) или редактирования товара.
    /// </summary>
    /// <param name="product">Товар.</param>
    private void OpenProductEditor(Product product)
    {
        // Одновременно может быть открыто не более одного окна редактирования
        if (ProductEditWindow.IsOpen)
        {
            Dialogs.Warning("Окно редактирования товара уже открыто. Завершите работу в нём, затем откройте другой товар.");
            return;
        }

        var editor = new ProductEditWindow(product) { Owner = this };
        if (editor.ShowDialog() == true)
        {
            LoadProducts();
        }
    }

    /// <summary>
    /// Удаляет товар: запрещено, если он есть в заказах; иначе — после подтверждения.
    /// </summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Данные события.</param>
    private void DeleteProductButtonClick(object sender, RoutedEventArgs e)
    {
        if (!((sender as FrameworkElement)?.DataContext is Product product))
        {
            return;
        }

        try
        {
            if (Database.IsProductInOrders(product.ProductId))
            {
                Dialogs.Warning($"Товар «{product.Name}» нельзя удалить: он присутствует в заказах. "
                    + "Чтобы удалить товар, сначала удалите заказы с этим товаром или измените их состав.",
                    "Удаление невозможно");
                return;
            }

            if (!Dialogs.Confirm($"Удалить товар «{product.Name}»?\nДействие необратимо.", "Удаление товара"))
            {
                return;
            }

            Database.DeleteProduct(product.ProductId);
            ImageService.DeleteProductImage(product.PhotoPath);
            DebugLog.Info($"Удалён товар {product.Article}");
            LoadProducts();
        }
        catch (Exception exception)
        {
            Dialogs.DatabaseError(exception);
        }
    }

    /// <summary>
    /// Открывает окно заказов.
    /// </summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Данные события.</param>
    private void OrdersButtonClick(object sender, RoutedEventArgs e)
    {
        // Окно заказов открывается поверх; кнопка «Назад» возвращает к списку товаров
        Hide();
        new OrderListWindow().ShowDialog();
        Show();
    }

    /// <summary>
    /// Завершает сеанс и возвращает на окно входа.
    /// </summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Данные события.</param>
    private void LogoutButtonClick(object sender, RoutedEventArgs e)
    {
        Session.CurrentUser = null;
        var login = new LoginWindow();
        Application.Current.MainWindow = login;
        login.Show();
        Close();
    }
}

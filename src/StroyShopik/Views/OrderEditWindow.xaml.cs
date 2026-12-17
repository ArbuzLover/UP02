using System.Windows;
using StroyShopik.Data;
using StroyShopik.Models;
using StroyShopik.Services;

namespace StroyShopik.Views;

/// <summary>Форма добавления и редактирования заказа (только администратор).</summary>
public partial class OrderEditWindow : Window
{
    /// <summary>
    /// Редактируемый заказ (или пустой объект при добавлении).
    /// </summary>
    private readonly Order editedOrder;
    /// <summary>
    /// Признак добавления нового заказа.
    /// </summary>
    private readonly bool isNewOrder;
    /// <summary>
    /// Артикулы товаров для проверки состава заказа.
    /// </summary>
    private List<LookupItem> productArticles = new List<LookupItem>();

    /// <summary>
    /// Создаёт окно и подготавливает его к работе.
    /// </summary>
    /// <param name="order">Редактируемый заказ или null — для добавления нового.</param>
    public OrderEditWindow(Order order)
    {
        InitializeComponent();
        isNewOrder = order == null;
        editedOrder = order ?? new Order();
        HeaderTextBlock.Text = isNewOrder ? "Добавление заказа" : "Редактирование заказа";
        Title = (isNewOrder ? "Добавление заказа" : "Редактирование заказа") + " — СтройМатериалы";

        LoadLookups();
        FillForm();
    }

    /// <summary>
    /// Заполняет выпадающие списки и список артикулов из БД.
    /// </summary>
    private void LoadLookups()
    {
        try
        {
            StatusComboBox.ItemsSource = Database.GetOrderStatuses();
            PickupComboBox.ItemsSource = Database.GetPickupPoints();
            ClientComboBox.ItemsSource = Database.GetOrderClients();
            productArticles = Database.GetProductArticles();
        }
        catch (Exception exception)
        {
            Dialogs.DatabaseError(exception);
        }
    }

    /// <summary>
    /// Загружает данные заказа в поля формы (для нового заказа — значения по умолчанию).
    /// </summary>
    private void FillForm()
    {
        if (isNewOrder)
        {
            NumberLabel.Visibility = Visibility.Collapsed;
            NumberTextBox.Visibility = Visibility.Collapsed;
            OrderDatePicker.SelectedDate = DateTime.Today;
            DeliveryDatePicker.SelectedDate = DateTime.Today.AddDays(7);
            StatusComboBox.SelectedItem = (StatusComboBox.ItemsSource as List<LookupItem>)?.FirstOrDefault();
            return;
        }

        NumberTextBox.Text = editedOrder.OrderId.ToString();
        ArticleTextBox.Text = editedOrder.ArticleText;
        OrderDatePicker.SelectedDate = editedOrder.OrderDate;
        DeliveryDatePicker.SelectedDate = editedOrder.DeliveryDate;
        StatusComboBox.SelectedItem = (StatusComboBox.ItemsSource as List<LookupItem>)
            ?.FirstOrDefault(item => item.Id == editedOrder.StatusId);
        PickupComboBox.SelectedItem = (PickupComboBox.ItemsSource as List<LookupItem>)
            ?.FirstOrDefault(item => item.Id == editedOrder.PickupPointId);
        ClientComboBox.SelectedItem = (ClientComboBox.ItemsSource as List<LookupItem>)
            ?.FirstOrDefault(item => item.Id == editedOrder.ClientId);
    }

    /// <summary>
    /// Проверяет данные формы и сохраняет заказ вместе с составом.
    /// </summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Данные события.</param>
    private void SaveButtonClick(object sender, RoutedEventArgs e)
    {
        var errors = new List<string>();

        List<OrderLine> lines = OrderParser.Parse(ArticleTextBox.Text, productArticles, out List<string> lineErrors);
        errors.AddRange(lineErrors);

        if (StatusComboBox.SelectedItem == null)
        {
            errors.Add("Выберите статус заказа.");
        }

        if (PickupComboBox.SelectedItem == null)
        {
            errors.Add("Выберите адрес пункта выдачи.");
        }

        if (ClientComboBox.SelectedItem == null)
        {
            errors.Add("Выберите клиента, на которого оформлен заказ.");
        }

        DateTime? orderDate = OrderDatePicker.SelectedDate;
        DateTime? deliveryDate = DeliveryDatePicker.SelectedDate;
        if (orderDate == null)
        {
            errors.Add("Укажите дату заказа.");
        }

        if (deliveryDate == null)
        {
            errors.Add("Укажите дату выдачи.");
        }

        if (orderDate != null && deliveryDate != null && deliveryDate < orderDate)
        {
            errors.Add("Дата выдачи не может быть раньше даты заказа.");
        }

        if (errors.Count > 0)
        {
            Dialogs.Error("Данные не сохранены. Исправьте ошибки и повторите сохранение:\n\n• "
                + string.Join("\n• ", errors), "Ошибка ввода данных");
            return;
        }

        var order = new Order
        {
            OrderId = isNewOrder ? 0 : editedOrder.OrderId,
            ReceiveCode = editedOrder.ReceiveCode,
            ClientId = ((LookupItem)ClientComboBox.SelectedItem).Id,
            StatusId = ((LookupItem)StatusComboBox.SelectedItem).Id,
            PickupPointId = ((LookupItem)PickupComboBox.SelectedItem).Id,
            OrderDate = orderDate.Value,
            DeliveryDate = deliveryDate.Value,
            Lines = lines
        };

        try
        {
            Database.SaveOrder(order);
            DebugLog.Info(isNewOrder ? $"Добавлен заказ {order.OrderId}" : $"Изменён заказ {order.OrderId}");
            DialogResult = true;
        }
        catch (Exception exception)
        {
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

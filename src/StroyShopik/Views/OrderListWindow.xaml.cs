using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using StroyShopik.Data;
using StroyShopik.Models;
using StroyShopik.Services;

namespace StroyShopik.Views;

/// <summary>Список заказов. Менеджер только просматривает, администратор добавляет, редактирует и удаляет.</summary>
public partial class OrderListWindow : Window
{
    /// <summary>
    /// Создаёт окно и подготавливает его к работе.
    /// </summary>
    public OrderListWindow()
    {
        InitializeComponent();
        UserNameTextBlock.Text = Session.DisplayName;
        AddOrderButton.Visibility = Session.IsAdministrator ? Visibility.Visible : Visibility.Collapsed;
        LoadOrders();
    }

    /// <summary>
    /// Загружает заказы из БД и выводит их в список.
    /// </summary>
    private void LoadOrders()
    {
        try
        {
            List<Order> orders = Database.GetOrders();
            foreach (Order order in orders)
            {
                order.ShowDeleteButton = Session.IsAdministrator;
            }

            OrdersListBox.ItemsSource = orders;
            EmptyTextBlock.Visibility = orders.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            CountTextBlock.Text = $"Заказов: {orders.Count}";
        }
        catch (Exception exception)
        {
            Dialogs.DatabaseError(exception);
        }
    }

    /// <summary>
    /// Закрывает окно заказов и возвращает к списку товаров.
    /// </summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Данные события.</param>
    private void BackButtonClick(object sender, RoutedEventArgs e)
    {
        Close();
    }

    /// <summary>
    /// Открывает форму добавления заказа.
    /// </summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Данные события.</param>
    private void AddOrderButtonClick(object sender, RoutedEventArgs e)
    {
        OpenOrderEditor(null);
    }

    /// <summary>
    /// Нажатие на карточку заказа открывает форму редактирования (только администратор).
    /// </summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Данные события.</param>
    private void OrdersListBoxPreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!Session.IsAdministrator)
        {
            return;
        }

        var source = e.OriginalSource as DependencyObject;
        if (FindAncestor<Button>(source) != null)
        {
            return;
        }

        var item = FindAncestor<ListBoxItem>(source);
        if (item?.DataContext is Order order)
        {
            OpenOrderEditor(order);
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

            current = current is Visual ? VisualTreeHelper.GetParent(current) : LogicalTreeHelper.GetParent(current);
        }

        return null;
    }

    /// <summary>
    /// Открывает форму добавления (order = null) или редактирования заказа и обновляет список после сохранения.
    /// </summary>
    /// <param name="order">Заказ.</param>
    private void OpenOrderEditor(Order order)
    {
        var editor = new OrderEditWindow(order) { Owner = this };
        if (editor.ShowDialog() == true)
        {
            LoadOrders();
        }
    }

    /// <summary>
    /// Удаляет заказ после подтверждения.
    /// </summary>
    /// <param name="sender">Источник события.</param>
    /// <param name="e">Данные события.</param>
    private void DeleteOrderButtonClick(object sender, RoutedEventArgs e)
    {
        if (!((sender as FrameworkElement)?.DataContext is Order order))
        {
            return;
        }

        if (!Dialogs.Confirm($"Удалить заказ № {order.OrderId} ({order.ArticleText})?\nДействие необратимо.",
                "Удаление заказа"))
        {
            return;
        }

        try
        {
            Database.DeleteOrder(order.OrderId);
            DebugLog.Info($"Удалён заказ {order.OrderId}");
            LoadOrders();
        }
        catch (Exception exception)
        {
            Dialogs.DatabaseError(exception);
        }
    }
}

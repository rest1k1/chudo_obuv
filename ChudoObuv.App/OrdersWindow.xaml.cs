using System.Windows;
using System.Windows.Controls;

namespace ChudoObuv;

public partial class OrdersWindow : Window
{
    private bool IsAdministrator => AppState.CurrentUser?.Role == "Администратор";

    public OrdersWindow()
    {
        InitializeComponent();
        SaveDateButton.Visibility = IsAdministrator ? Visibility.Visible : Visibility.Collapsed;
        OrderDateBox.Visibility = IsAdministrator ? Visibility.Visible : Visibility.Collapsed;
        LoadOrders();
    }

    private void LoadOrders(int? selectedOrderId = null)
    {
        List<OrderSummary> orders = StoreRepository.GetOrders();
        OrdersGrid.ItemsSource = orders;
        if (selectedOrderId is int orderId)
        {
            OrdersGrid.SelectedItem = orders.FirstOrDefault(order => order.OrderId == orderId);
        }

        if (OrdersGrid.SelectedItem is null && orders.Count > 0)
        {
            OrdersGrid.SelectedIndex = 0;
        }

        if (orders.Count == 0)
        {
            LinesGrid.ItemsSource = null;
            OrderDateBox.SelectedDate = null;
        }
    }

    private void LoadSelectedOrder()
    {
        if (OrdersGrid.SelectedItem is not OrderSummary order)
        {
            LinesGrid.ItemsSource = null;
            OrderDateBox.SelectedDate = null;
            return;
        }

        LinesGrid.ItemsSource = StoreRepository.GetOrderLines(order.OrderId);
        OrderDateBox.SelectedDate = StoreRepository.GetOrderDate(order.OrderId).Date;
        OrderDateBox.IsEnabled = IsAdministrator;
        SaveDateButton.IsEnabled = IsAdministrator;
    }

    private void Order_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded)
        {
            LoadSelectedOrder();
        }
    }

    private void NewOrder_Click(object sender, RoutedEventArgs e)
    {
        NewOrderWindow window = new() { Owner = this };
        if (window.ShowDialog() == true)
        {
            LoadOrders();
        }
    }

    private void AddItem_Click(object sender, RoutedEventArgs e)
    {
        if (OrdersGrid.SelectedItem is not OrderSummary order)
        {
            MessageBox.Show("Сначала выберите заказ, в который нужно добавить товар.",
                "Не выбран заказ", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        AddOrderItemWindow window = new(order.OrderId) { Owner = this };
        if (window.ShowDialog() == true)
        {
            LoadOrders(order.OrderId);
        }
    }

    private void RemoveItem_Click(object sender, RoutedEventArgs e)
    {
        if (LinesGrid.SelectedItem is not OrderLine line)
        {
            MessageBox.Show("Выберите товарную позицию в составе заказа.",
                "Не выбрана позиция", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        MessageBoxResult answer = MessageBox.Show(
            $"Удалить из заказа «{line.ProductTitle}», размер {line.Size:0.##}, количество {line.Amount}?",
            "Подтверждение удаления",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (answer != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            StoreRepository.RemoveOrderItem(line);
            LoadOrders(line.OrderId);
        }
        catch (Exception exception)
        {
            ShowError("Не удалось удалить товарную позицию.", exception);
        }
    }

    private void DeleteOrder_Click(object sender, RoutedEventArgs e)
    {
        if (OrdersGrid.SelectedItem is not OrderSummary order)
        {
            MessageBox.Show("Выберите заказ для удаления.", "Не выбран заказ",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        MessageBoxResult answer = MessageBox.Show(
            $"Удалить заказ №{order.OrderId} клиента {order.CustomerName}? Количество товара будет возвращено на склад.",
            "Подтверждение удаления заказа",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (answer != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            StoreRepository.DeleteOrder(order.OrderId);
            LoadOrders();
        }
        catch (Exception exception)
        {
            ShowError("Не удалось удалить заказ.", exception);
        }
    }

    private void SaveDate_Click(object sender, RoutedEventArgs e)
    {
        if (!IsAdministrator || OrdersGrid.SelectedItem is not OrderSummary order)
        {
            return;
        }

        if (OrderDateBox.SelectedDate is not DateTime date)
        {
            MessageBox.Show("Выберите корректную дату заказа.", "Не указана дата",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            StoreRepository.UpdateOrderDate(order.OrderId, date);
            LoadOrders(order.OrderId);
            MessageBox.Show("Дата заказа изменена.", "Изменения сохранены",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception exception)
        {
            ShowError("Не удалось изменить дату заказа.", exception);
        }
    }

    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        int? selectedId = (OrdersGrid.SelectedItem as OrderSummary)?.OrderId;
        LoadOrders(selectedId);
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private static void ShowError(string message, Exception exception)
    {
        MessageBox.Show($"{message}\n{exception.GetBaseException().Message}",
            "Ошибка работы с заказами", MessageBoxButton.OK, MessageBoxImage.Error);
    }
}

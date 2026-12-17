using BookStore.Data;
using BookStore.Models;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Linq;
using System.Windows;

namespace BookStore
{
    /// <summary>
    /// Окно управления заказами.
    /// </summary>
    public partial class OrdersWindow : Window
    {
        private readonly AppDbContext _database = new();

        public OrdersWindow()
        {
            InitializeComponent();

            LoadOrders();
        }

        private List<Order> allOrders = new();

        /// <summary>
        /// Загрузка заказов.
        /// </summary>
        private void LoadOrders()
        {
            try
            {
                allOrders =
                    _database.Orders
                        .Include(order => order.StatusInfo)
                        .Include(order => order.Client)
                        .Include(order => order.OrderItems)
                            .ThenInclude(item => item.Product)
                        .ToList();

                OrdersGrid.ItemsSource = allOrders;
            }
            catch (Exception exception)
            {
                MessageBox.Show(
                    $"Ошибка загрузки заказов.\n{exception.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Сохранение изменений заказов.
        /// </summary>
        private void SaveButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            try
            {
                OrdersGrid.CommitEdit(
                    System.Windows.Controls.DataGridEditingUnit.Cell,
                    true);
                OrdersGrid.CommitEdit(
                    System.Windows.Controls.DataGridEditingUnit.Row,
                    true);

                foreach (Order order in allOrders)
                {
                    if (!string.IsNullOrWhiteSpace(order.PendingStatus))
                    {
                        OrderStatus? status =
                            _database.OrderStatuses.SingleOrDefault(
                                item => item.Name == order.PendingStatus);

                        if (status is null)
                        {
                            MessageBox.Show(
                                $"Статус «{order.PendingStatus}» не существует.",
                                "Проверка данных",
                                MessageBoxButton.OK,
                                MessageBoxImage.Warning);

                            return;
                        }

                        order.StatusId = status.Id;
                        order.StatusInfo = status;
                        order.PendingStatus = null;
                    }

                    if (!DateTime.TryParseExact(
                        order.DeliveryDate,
                        ["dd.MM.yyyy", "yyyy-MM-dd"],
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out DateTime deliveryDate))
                    {
                        MessageBox.Show(
                            $"У заказа №{order.OrderNumber} указана неверная дата доставки.",
                            "Проверка данных",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);

                        return;
                    }

                    order.DeliveryDate =
                        deliveryDate.ToString(
                            "dd.MM.yyyy",
                            CultureInfo.InvariantCulture);
                }

                _database.SaveChanges();

                MessageBox.Show(
                    "Изменения сохранены",
                    "Успех",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception exception)
            {
                MessageBox.Show(
                    $"Ошибка сохранения.\n{exception.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void Back_Click(
            object sender,
            RoutedEventArgs e)
        {
            Close();
        }

        /// <summary>
        /// Выполняет поиск заказа по его номеру.
        /// </summary>
        private void SearchButton_Click(
    object sender,
    RoutedEventArgs e)
        {
            string search = SearchBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(search))
            {
                MessageBox.Show(
                    "Необходимо ввести номер заказа.",
                    "Предупреждение",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            if (!int.TryParse(search, out _))
            {
                MessageBox.Show(
                    "Номер заказа должен содержать только цифры.",
                    "Ошибка ввода",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            List<Order> foundOrders =
                allOrders.Where(order =>
                    order.OrderNumber.ToString() == search)
                .ToList();

            if (foundOrders.Count == 0)
            {
                MessageBox.Show(
                    "Заказ с таким номером не найден.",
                    "Информация",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }

            OrdersGrid.ItemsSource = foundOrders;
        }

        /// <summary>
        /// Сбрасывает результаты поиска и отображает все заказы.
        /// </summary>
        private void ResetButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            SearchBox.Clear();

            OrdersGrid.ItemsSource = allOrders;
        }
    }
}

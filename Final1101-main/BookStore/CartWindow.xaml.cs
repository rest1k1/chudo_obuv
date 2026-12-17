using BookStore.Data;
using BookStore.Models;
using BookStore.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace BookStore
{
    /// <summary>
    /// Окно корзины.
    /// </summary>
    public partial class CartWindow : Window
    {
        public CartWindow()
        {
            InitializeComponent();

            OrdersGrid.ItemsSource = Cart.Items;

            UpdateTotal();
        }

        /// <summary>
        /// Удаление товара из корзины.
        /// </summary>
        private void Delete_Click(
            object sender,
            RoutedEventArgs e)
        {

            MessageBoxResult result = MessageBox.Show(
                "Удалить товар из корзины?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
            {
                return;
            }

            CartItem? selectedItem =
                (sender as Button)?.DataContext as CartItem;

            if (selectedItem == null)
            {
                return;
            }

            Cart.Items.Remove(selectedItem);

            OrdersGrid.Items.Refresh();

            UpdateTotal();

            if (LoginWindow.CurrentUser != null)
            {
                try
                {
                    CartStorageService.SaveCart();
                }
                catch (Exception exception)
                {
                    MessageBox.Show(
                        $"Изменение корзины не удалось сохранить.\n{exception.Message}",
                        "Ошибка сохранения",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
            }

            if (Cart.Items.Count == 0)
            {
                Close();
            }

            if (Application.Current.MainWindow
                is MainWindow mainWindow)
            {
                mainWindow.UpdateOrdersButton();
                mainWindow.UpdateCartButton();
            }
        }

        /// <summary>
        /// Оформляет заказ.
        /// </summary>
        private void Checkout_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (Cart.Items.Count == 0)
            {
                MessageBox.Show(
                    "Добавьте хотя бы один товар перед оформлением заказа.",
                    "Пустая корзина",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            try
            {
                string? clientName = null;

                if (LoginWindow.CurrentUser != null)
                {
                    clientName =
                        LoginWindow.CurrentUser.FullName;
                }

                int suggestedOrderNumber;
                using (var context = new AppDbContext())
                {
                    suggestedOrderNumber = context.Orders.Any()
                        ? context.Orders.Max(order => order.OrderNumber) + 1
                        : 1;
                }

                SaveFileDialog dialog =
                    new SaveFileDialog
                    {
                        Filter = "Text file (*.txt)|*.txt",
                        FileName = $"Order_{suggestedOrderNumber}.txt"
                    };

                if (dialog.ShowDialog() != true)
                {
                    MessageBox.Show(
                        "Оформление заказа отменено. Заказ не сохранён.",
                        "Заказ отменён",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);

                    return;
                }

                string receiptPath = dialog.FileName;
                int orderNumber = 0;
                int receiveCode = 0;
                using var strategyContext = new AppDbContext();
                var executionStrategy =
                    strategyContext.Database.CreateExecutionStrategy();

                executionStrategy.Execute(() =>
                {
                    using var context = new AppDbContext();
                    using var transaction =
                        context.Database.BeginTransaction();

                    orderNumber = context.Orders.Any()
                        ? context.Orders.Max(order => order.OrderNumber) + 1
                        : 1;

                    int newStatusId = context.OrderStatuses
                        .Where(status => status.Name == "Новый")
                        .Select(status => status.Id)
                        .Single();

                    receiveCode = Random.Shared.Next(100, 1000);

                    Order order = new Order
                    {
                        OrderNumber = orderNumber,

                        OrderDate = DateTime.Now
                            .ToString("dd.MM.yyyy HH:mm:ss"),

                        DeliveryDate = DateTime.Now
                            .AddDays(3)
                            .ToString("dd.MM.yyyy"),

                        StatusId = newStatusId,

                        ClientId = LoginWindow.CurrentUser?.Id,

                        CodeForReceive = receiveCode
                    };

                    context.Orders.Add(order);
                    context.SaveChanges();

                    foreach (CartItem item in Cart.Items)
                    {
                        OrderItem orderItem = new OrderItem
                        {
                            OrderId = order.Id,

                            ProductId = item.Product.Id,

                            Quantity = item.Quantity,

                            UnitPrice = item.UnitPrice
                        };

                        context.OrderItems.Add(orderItem);
                    }

                    context.SaveChanges();
                    transaction.Commit();
                });

                SaveReceiptToFile(
                    receiptPath,
                    orderNumber,
                    clientName,
                    receiveCode);

                MessageBox.Show(
                    $"Заказ №{orderNumber} оформлен",
                    "Успех",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                Cart.Items.Clear();

                CartStorageService.ClearCart();

                OrdersGrid.Items.Refresh();

                UpdateTotal();

                if (Application.Current.MainWindow
                    is MainWindow mainWindow)
                {
                    mainWindow.UpdateOrdersButton();
                    mainWindow.UpdateCartButton();
                }

                Close();
            }
            catch (Exception exception)
            {
                MessageBox.Show(
                    $"Ошибка оформления заказа.\n{exception.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Обновление итоговой суммы.
        /// </summary>
        private void UpdateTotal()
        {
            decimal total =
                Cart.Items.Sum(item =>
                    (decimal)item.UnitPrice
                    * item.Quantity);

            TotalText.Text =
                $"Сумма заказа: {total} руб.";
        }

        /// <summary>
        /// Сохраняет талон заказа в текстовый файл.
        /// </summary>
        private void SaveReceiptToFile(
            string receiptPath,
            int orderNumber,
            string? clientName,
            int receiveCode)
        {
            try
            {
                StringBuilder stringbuilder =
                    new StringBuilder();

                stringbuilder.AppendLine(
                    "=== ТАЛОН ЗАКАЗА ===");

                stringbuilder.AppendLine(
                    $"Дата: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");

                stringbuilder.AppendLine(
                    $"Номер заказа: {orderNumber}");

                stringbuilder.AppendLine(
                    $"Код получения: {receiveCode}");


                stringbuilder.AppendLine();

                stringbuilder.AppendLine("СОСТАВ ЗАКАЗА:");

                foreach (var item in Cart.Items)
                {
                    stringbuilder.AppendLine(
                        $"{item.Product.Name} x{item.Quantity} = " +
                        $"{item.UnitPrice * item.Quantity} руб.");
                }

                decimal total =
                    Cart.Items.Sum(item =>
                        (decimal)item.UnitPrice
                        * item.Quantity);

                stringbuilder.AppendLine();

                stringbuilder.AppendLine(
                    $"ИТОГО: {total} руб.");

                File.WriteAllText(
                    receiptPath,
                    stringbuilder.ToString());

                MessageBox.Show(
                    "Талон заказа успешно сохранён.",
                    "Сохранение файла",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception exception)
            {
                MessageBox.Show(
                    $"Ошибка сохранения файла.\n{exception.Message}",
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
    }
}

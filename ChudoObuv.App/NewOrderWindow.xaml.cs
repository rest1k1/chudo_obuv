using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace ChudoObuv;

public partial class NewOrderWindow : Window
{
    private List<Product> _products = [];

    public NewOrderWindow()
    {
        InitializeComponent();
        CustomerBox.ItemsSource = StoreRepository.GetCustomers();
        CustomerBox.SelectedIndex = 0;
        DateBox.SelectedDate = DateTime.Today;
        LoadProducts();
    }

    private void LoadProducts()
    {
        _products = StoreRepository.GetProducts(SearchBox.Text, "", "none")
            .Where(product => product.AvailableAmount > 0)
            .ToList();
        ProductsList.ItemsSource = _products;
        if (_products.Count > 0 && ProductsList.SelectedItem is null)
        {
            ProductsList.SelectedIndex = 0;
        }
    }

    private void Search_Changed(object sender, TextChangedEventArgs e)
    {
        LoadProducts();
    }

    private void Product_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (ProductsList.SelectedItem is not Product product)
        {
            SizeBox.ItemsSource = null;
            SelectedProductText.Text = "";
            return;
        }

        List<StockSize> availableSizes = StoreRepository.GetSizes(product.ProductId)
            .Where(size => size.AvailableAmount > 0)
            .ToList();
        SizeBox.ItemsSource = availableSizes;
        SizeBox.SelectedIndex = availableSizes.Count > 0 ? 0 : -1;
        SelectedProductText.Text = $"{product.Title}\nПроизводитель: {product.Manufacturer}\nЦена: {product.DisplayPrice:N2} ₽";
    }

    private void Create_Click(object sender, RoutedEventArgs e)
    {
        if (CustomerBox.SelectedItem is not StoreUser customer)
        {
            MessageBox.Show("Выберите клиента из списка.", "Не выбран клиент",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (ProductsList.SelectedItem is not Product product)
        {
            MessageBox.Show("Выберите модель с доступным количеством.", "Не выбрана модель",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (SizeBox.SelectedItem is not StockSize size)
        {
            MessageBox.Show("Выберите доступный размер.", "Не выбран размер",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (DateBox.SelectedDate is not DateTime orderDate)
        {
            MessageBox.Show("Укажите дату заказа.", "Не указана дата",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!int.TryParse(AmountBox.Text, NumberStyles.None, CultureInfo.InvariantCulture, out int amount)
            || amount <= 0)
        {
            MessageBox.Show("Введите целое количество пар больше нуля.", "Некорректное количество",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (amount > size.AvailableAmount)
        {
            MessageBox.Show($"На складе доступно только {size.AvailableAmount} пар размера {size.Size:0.##}.",
                "Недостаточно товара", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            StoreRepository.CreateOrder(customer.UserId, orderDate, product.ProductId, size.Size, amount);
            DialogResult = true;
        }
        catch (Exception exception)
        {
            MessageBox.Show($"Не удалось создать заказ.\n{exception.GetBaseException().Message}",
                "Ошибка создания заказа", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}

using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace ChudoObuv;

public partial class AddOrderItemWindow : Window
{
    private readonly int _orderId;
    private List<Product> _products = [];

    public AddOrderItemWindow(int orderId)
    {
        InitializeComponent();
        _orderId = orderId;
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

        List<StockSize> sizes = StoreRepository.GetSizes(product.ProductId)
            .Where(size => size.AvailableAmount > 0)
            .ToList();
        SizeBox.ItemsSource = sizes;
        SizeBox.SelectedIndex = sizes.Count > 0 ? 0 : -1;
        SelectedProductText.Text = $"{product.Title}\n{product.Manufacturer}\nЦена: {product.DisplayPrice:N2} ₽";
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        if (ProductsList.SelectedItem is not Product product
            || SizeBox.SelectedItem is not StockSize size)
        {
            MessageBox.Show("Выберите модель и доступный размер.", "Не выбрана позиция",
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
            MessageBox.Show($"На складе доступно только {size.AvailableAmount} пар выбранного размера.",
                "Недостаточно товара", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            StoreRepository.AddOrderItem(_orderId, product.ProductId, size.Size, amount);
            DialogResult = true;
        }
        catch (Exception exception)
        {
            MessageBox.Show($"Не удалось добавить товарную позицию.\n{exception.GetBaseException().Message}",
                "Ошибка добавления", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}

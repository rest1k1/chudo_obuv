using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace ChudoObuv;

public partial class ProductDetailsWindow : Window
{
    private Product? _product;

    public ProductDetailsWindow(int productId)
    {
        InitializeComponent();
        LoadProduct(productId);
    }

    private void LoadProduct(int productId)
    {
        _product = StoreRepository.GetProduct(productId);
        if (_product is null)
        {
            MessageBox.Show("Выбранная модель не найдена в каталоге.", "Товар не найден",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            Close();
            return;
        }

        Title = $"{_product.Title} — Чудо Обувь";
        ProductImage.Source = new BitmapImage(new Uri(_product.ImagePath));
        TitleText.Text = _product.Title;
        ManufacturerText.Text = $"Производитель: {_product.Manufacturer}";
        CategoryText.Text = $"Категория: {_product.Category} / {_product.Subcategory}";
        PriceText.Text = $"Цена: {_product.DisplayPrice:N2} ₽";
        MaterialText.Text = $"Состав: {_product.Material}";
        DescriptionText.Text = $"Описание: {_product.Description}";
        List<StockSize> sizes = StoreRepository.GetSizes(productId);
        SizesList.ItemsSource = sizes;
        SizeBox.ItemsSource = sizes.Where(size => size.AvailableAmount > 0).ToList();
        AddButton.IsEnabled = AppState.CurrentUser is not null;
        if (AppState.CurrentUser is null)
        {
            AddButton.Content = "Войдите, чтобы заказать";
        }

        if (SizeBox.Items.Count > 0)
        {
            SizeBox.SelectedIndex = 0;
        }
    }

    private void Size_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (SizeBox.SelectedItem is StockSize selected)
        {
            AmountBox.Text = selected.AvailableAmount > 0 ? "1" : "0";
        }
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        if (_product is null || AppState.CurrentUser is null)
        {
            MessageBox.Show("Для оформления заказа войдите в систему по логину пользователя.",
                "Требуется авторизация", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (SizeBox.SelectedItem is not StockSize size)
        {
            MessageBox.Show("Выберите размер, доступный для заказа.", "Не выбран размер",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!int.TryParse(AmountBox.Text, NumberStyles.None, CultureInfo.InvariantCulture, out int amount)
            || amount <= 0)
        {
            MessageBox.Show("Введите целое количество пар больше нуля.", "Некорректное количество",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            AmountBox.Focus();
            return;
        }

        int inCart = AppState.Cart
            .Where(line => line.Product.ProductId == _product.ProductId && line.Size == size.Size)
            .Sum(line => line.Amount);
        if (amount + inCart > size.AvailableAmount)
        {
            MessageBox.Show($"Для размера {size.Size:0.##} доступно {size.AvailableAmount} пар; в корзине уже {inCart}.",
                "Недостаточно товара", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        AppState.Cart.Add(new CartLine(_product, size.Size, amount));
        MessageBox.Show("Товарная позиция добавлена в корзину.", "Корзина",
            MessageBoxButton.OK, MessageBoxImage.Information);
        Close();
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}

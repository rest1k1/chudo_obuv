using System.Windows;
using System.Windows.Controls;

namespace ChudoObuv;

public partial class MainWindow : Window
{
    private bool _initializing;

    public MainWindow()
    {
        InitializeComponent();
        _initializing = true;
        CategoryBox.Items.Add("Все категории");
        foreach (string category in StoreRepository.GetCategories())
        {
            CategoryBox.Items.Add(category);
        }

        CategoryBox.SelectedIndex = 0;
        SortBox.SelectedIndex = 0;
        _initializing = false;
        RefreshCatalog();
        UpdateSessionControls();
    }

    private void RefreshCatalog()
    {
        string category = CategoryBox.SelectedIndex <= 0
            ? ""
            : CategoryBox.SelectedItem?.ToString() ?? "";
        string sort = (SortBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "none";
        List<Product> products = StoreRepository.GetProducts(SearchBox.Text, category, sort);
        ProductsList.ItemsSource = products;
        EmptyText.Visibility = products.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateSessionControls()
    {
        StoreUser? user = AppState.CurrentUser;
        UserText.Text = user?.FullName ?? "Гость";
        LoginButton.Visibility = user is null ? Visibility.Visible : Visibility.Collapsed;
        LogoutButton.Visibility = user is null ? Visibility.Collapsed : Visibility.Visible;
        OrdersButton.Visibility = user?.Role is "Администратор" or "Менеджер"
            ? Visibility.Visible
            : Visibility.Collapsed;
        CartButton.Visibility = user is null || AppState.Cart.Count == 0
            ? Visibility.Collapsed
            : Visibility.Visible;
        CartButton.Content = $"Корзина ({AppState.Cart.Sum(line => line.Amount)})";
    }

    private void Filters_Changed(object sender, RoutedEventArgs e)
    {
        if (!_initializing && IsLoaded)
        {
            RefreshCatalog();
        }
    }

    private void Product_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: Product product })
        {
            return;
        }

        ProductDetailsWindow window = new(product.ProductId) { Owner = this };
        window.ShowDialog();
        RefreshCatalog();
        UpdateSessionControls();
    }

    private void Login_Click(object sender, RoutedEventArgs e)
    {
        LoginWindow window = new() { Owner = this };
        if (window.ShowDialog() == true)
        {
            UpdateSessionControls();
        }
    }

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        MessageBoxResult result = MessageBox.Show(
            "Выйти из учётной записи? Текущая корзина будет очищена.",
            "Подтверждение выхода",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        AppState.CurrentUser = null;
        AppState.Cart.Clear();
        UpdateSessionControls();
    }

    private void Cart_Click(object sender, RoutedEventArgs e)
    {
        CartWindow window = new() { Owner = this };
        window.ShowDialog();
        RefreshCatalog();
        UpdateSessionControls();
    }

    private void Orders_Click(object sender, RoutedEventArgs e)
    {
        OrdersWindow window = new() { Owner = this };
        window.ShowDialog();
        RefreshCatalog();
    }
}

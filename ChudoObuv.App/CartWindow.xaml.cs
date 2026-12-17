using System.Windows;

namespace ChudoObuv;

public partial class CartWindow : Window
{
    public CartWindow()
    {
        InitializeComponent();
        CartGrid.ItemsSource = AppState.Cart;
        UpdateTotal();
    }

    private void UpdateTotal()
    {
        TotalText.Text = $"Итого: {AppState.Cart.Sum(line => line.Total):N2} ₽";
    }

    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: CartLine line })
        {
            MessageBoxResult answer = MessageBox.Show(
                $"Удалить «{line.Product.Title}», размер {line.Size:0.##}, из заказа?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
            if (answer == MessageBoxResult.Yes)
            {
                AppState.Cart.Remove(line);
                UpdateTotal();
            }
        }
    }

    private void Checkout_Click(object sender, RoutedEventArgs e)
    {
        if (AppState.CurrentUser is null)
        {
            MessageBox.Show("Войдите в систему, чтобы подтвердить заказ.", "Требуется авторизация",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (AppState.Cart.Count == 0)
        {
            MessageBox.Show("В корзине нет товаров. Вернитесь в каталог и добавьте товарные позиции.",
                "Пустой заказ", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        MessageBoxResult answer = MessageBox.Show(
            $"Подтвердить заказ на сумму {AppState.Cart.Sum(line => line.Total):N2} ₽?",
            "Подтверждение заказа",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            StoreRepository.PlaceOrder(AppState.CurrentUser.UserId, AppState.Cart.ToList());
            AppState.Cart.Clear();
            MessageBox.Show("Заказ оформлен. Доступное количество товара обновлено.",
                "Заказ оформлен", MessageBoxButton.OK, MessageBoxImage.Information);
            Close();
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"Не удалось оформить заказ. Проверьте наличие выбранного размера и повторите попытку.\n{exception.GetBaseException().Message}",
                "Ошибка оформления заказа",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}

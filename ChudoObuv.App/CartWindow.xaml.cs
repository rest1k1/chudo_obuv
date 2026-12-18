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

    private void ChangeAmount_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement
            {
                Tag: string action,
                DataContext: CartLine line
            })
        {
            return;
        }

        if (action == "decrease")
        {
            if (line.Amount == 1)
            {
                MessageBox.Show(
                    "Количество не может быть меньше одной пары. Чтобы убрать позицию, нажмите «Удалить».",
                    "Минимальное количество",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            ReplaceCartLine(line, line.Amount - 1);
            return;
        }

        if (action != "increase")
        {
            return;
        }

        try
        {
            int availableAmount = StoreRepository.GetSizes(line.Product.ProductId)
                .FirstOrDefault(size => size.Size == line.Size)
                ?.AvailableAmount ?? 0;
            int amountInCart = AppState.Cart
                .Where(item =>
                    item.Product.ProductId == line.Product.ProductId &&
                    item.Size == line.Size)
                .Sum(item => item.Amount);
            if (amountInCart >= availableAmount)
            {
                MessageBox.Show(
                    $"Для размера {line.Size:0.##} доступно {availableAmount} пар. Уменьшите количество или удалите позицию.",
                    "Недостаточно товара",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            ReplaceCartLine(line, line.Amount + 1);
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"Не удалось изменить количество товара.\n{exception.GetBaseException().Message}",
                "Ошибка изменения количества",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void ReplaceCartLine(CartLine line, int amount)
    {
        int index = AppState.Cart.IndexOf(line);
        if (index >= 0)
        {
            AppState.Cart[index] = line with { Amount = amount };
            UpdateTotal();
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

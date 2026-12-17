using System.Windows;

namespace ChudoObuv;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
        LoginBox.Focus();
    }

    private void Login_Click(object sender, RoutedEventArgs e)
    {
        string login = LoginBox.Text.Trim();
        if (login.Length == 0)
        {
            MessageBox.Show(
                "Введите логин пользователя. Пароль для входа не требуется.",
                "Не указан логин",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        try
        {
            StoreUser? user = StoreRepository.FindUser(login);
            if (user is null)
            {
                MessageBox.Show(
                    "Пользователь с таким логином не найден. Проверьте логин в списке пользователей и попробуйте снова.",
                    "Ошибка авторизации",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }

            AppState.CurrentUser = user;
            DialogResult = true;
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"Не удалось выполнить вход.\n{exception.GetBaseException().Message}",
                "Ошибка авторизации",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}

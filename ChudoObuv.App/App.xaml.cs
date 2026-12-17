using System.Windows;

namespace ChudoObuv;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            StoreRepository.Initialize();
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"Не удалось подготовить базу данных.\n{exception.GetBaseException().Message}",
                "Ошибка запуска",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }
}

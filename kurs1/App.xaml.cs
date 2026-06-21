using System;
using System.Windows;

namespace kurs1
{
    /// <summary>
    /// Логика взаимодействия для App.xaml
    /// </summary>
    public partial class App : Application
    {
        // Можно добавить глобальный обработчик ошибок
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Обработка неперехваченных исключений
            this.DispatcherUnhandledException += App_DispatcherUnhandledException;
        }

        private void App_DispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            MessageBox.Show("Произошла непредвиденная ошибка: " + e.Exception.Message,
                            "Критическая ошибка",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);

            // Позволяем программе попытаться продолжить работу (или ставим false, чтобы закрыть)
            e.Handled = true;
        }
    }
}
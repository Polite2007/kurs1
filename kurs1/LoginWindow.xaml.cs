using System;
using System.Windows;
using System.Windows.Input; // Важно для MouseButtonEventArgs

namespace kurs1
{
    public partial class LoginWindow : Window
    {
        SupabaseDataService _db = new SupabaseDataService();

        public LoginWindow()
        {
            InitializeComponent();
        }

        private async void Login_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await _db.Login(EmailBox.Text, PassBox.Password);
                MainWindow main = new MainWindow();
                main.Show();
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка входа: " + ex.Message);
            }
        }

        private void Reg_Click(object sender, RoutedEventArgs e)
        {
            RegisterWindow reg = new RegisterWindow();
            reg.Show();
            this.Close();
        }

        // --- ВОТ ЭТИ МЕТОДЫ ИСПРАВЛЯЮТ ОШИБКИ НА СКРИНШОТЕ ---

        private void Window_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed) DragMove();
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}
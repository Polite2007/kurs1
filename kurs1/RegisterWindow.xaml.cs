using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace kurs1
{
    // Класс для удобного хранения данных о группе
    public class GroupInfo
    {
        public string Name { get; set; }
        public int Year { get; set; }
    }

    public partial class RegisterWindow : Window
    {
        SupabaseDataService _db = new SupabaseDataService();

        // Тот самый список групп
        private List<GroupInfo> groups = new List<GroupInfo> {
            new GroupInfo { Name = "22ИСП1", Year = 4 }, new GroupInfo { Name = "22ИСП2", Year = 4 },
            new GroupInfo { Name = "22ИСС1", Year = 4 }, new GroupInfo { Name = "22ИСС2", Year = 4 },
            new GroupInfo { Name = "23ИСП1", Year = 3 }, new GroupInfo { Name = "23ИСП2", Year = 3 },
            new GroupInfo { Name = "23ИСС1", Year = 3 }, new GroupInfo { Name = "23ИСС2", Year = 3 },
            new GroupInfo { Name = "24ИСП1", Year = 2 }, new GroupInfo { Name = "24ИСП2", Year = 2 },
            new GroupInfo { Name = "24ИСП3", Year = 2 }, new GroupInfo { Name = "24ИСС1", Year = 2 },
            new GroupInfo { Name = "25ИСП1", Year = 1 }, new GroupInfo { Name = "25ИСП3", Year = 1 },
            new GroupInfo { Name = "25ИСС1", Year = 1 }
        };

        public RegisterWindow()
        {
            InitializeComponent();
            GroupBox.ItemsSource = groups;
        }

        private void RoleBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Проверка на null нужна, так как событие срабатывает при инициализации окна
            if (StudentFields == null) return;

            var selectedRole = ((ComboBoxItem)RoleBox.SelectedItem).Content.ToString();

            // Если студент - показываем поля группы, если нет - скрываем ТАК, чтобы они не занимали место
            if (selectedRole == "student")
            {
                StudentFields.Visibility = Visibility.Visible;
            }
            else
            {
                StudentFields.Visibility = Visibility.Collapsed; // Collapsed убирает элемент совсем
            }
        }

        private async void Register_Click(object sender, RoutedEventArgs e)
        {
            string fullName = FullNameBox.Text; // Получаем ФИО
            string email = EmailBox.Text;
            string pass = PassBox.Password;

            if (string.IsNullOrEmpty(fullName) || fullName.Length < 3)
            {
                MessageBox.Show("Введите корректное ФИО!");
                return;
            }

            string role = ((ComboBoxItem)RoleBox.SelectedItem).Content.ToString();
            string groupName = null;
            int? gradeLevel = null;

            if (role == "student")
            {
                var selectedGroup = (GroupInfo)GroupBox.SelectedItem;
                if (selectedGroup == null) { MessageBox.Show("Выберите группу!"); return; }
                groupName = selectedGroup.Name;
                gradeLevel = selectedGroup.Year;
            }

            try
            {
                // Передаем fullName пятым аргументом
                await _db.Register(email, pass, role, fullName, groupName, gradeLevel);
                MessageBox.Show("Регистрация успешна!");
                new LoginWindow().Show();
                this.Close();
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            new LoginWindow().Show();
            this.Close();
        }
        private void Exit_Click(object sender, RoutedEventArgs e) => Application.Current.Shutdown();
    }
}
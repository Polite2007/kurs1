using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace kurs1
{
    public partial class MainWindow : Window
    {
        private SupabaseDataService _db = new SupabaseDataService();
        private List<string> collegeGroups = new List<string> {
    "22ИСП1", "22ИСП2", "22ИСС1", "22ИСС2",
    "23ИСП1", "23ИСП2", "23ИСС1", "23ИСС2",
    "24ИСП1", "24ИСП2", "24ИСП3", "24ИСС1",
    "25ИСП1", "25ИСП3", "25ИСС1"
};

        public MainWindow()
        {
            InitializeComponent();
            ApplyPermissions();
            LoadData();
        }

        private void ApplyPermissions()
        {
            var p = SupabaseDataService.CurrentProfile;
            if (p == null) return;

            // Отображаем ФИО и Роль в боковой панели
            UserNameText.Text = string.IsNullOrEmpty(p.FullName) ? p.Email : p.FullName;
            UserRoleText.Text = $"{p.Role.ToUpper()} | {p.student_group ?? "Сотрудник"}";

            // Показываем нужные блоки кнопок в боковом меню
            AdminNav.Visibility = (p.Role == "admin") ? Visibility.Visible : Visibility.Collapsed;
            TeacherNav.Visibility = (p.Role == "teacher") ? Visibility.Visible : Visibility.Collapsed;
            StudentNav.Visibility = (p.Role == "student") ? Visibility.Visible : Visibility.Collapsed;

            // --- ЛОГИКА ДЛЯ РАЗДЕЛА ЗАДАНИЙ ---
            if (p.Role == "student")
            {
                // Убираем правую колонку с формой добавления (делаем ширину 0)
                if (AddTaskColumn != null) AddTaskColumn.Width = new GridLength(0);
                // Скрываем саму панель ввода
                if (AddTaskPanel != null) AddTaskPanel.Visibility = Visibility.Collapsed;
            }
            else
            {
                // Для преподавателей и админов возвращаем панель добавления
                if (AddTaskColumn != null) AddTaskColumn.Width = new GridLength(380);
                if (AddTaskPanel != null) AddTaskPanel.Visibility = Visibility.Visible;
            }
        }

        private async void LoadData()
        {
            try
            {
                // 1. Проверка авторизации
                var profile = SupabaseDataService.CurrentProfile;
                if (profile == null) return;

                // Переменные для удобства (объявляем ОДИН раз в начале метода)
                string role = profile.Role?.ToLower().Trim();
                string userGroup = profile.student_group;

                // 2. ЗАГРУЗКА ПРЕДМЕТОВ (Общие данные для всех выпадающих списков)
                // Грузим один раз из базы и раздаем всем ComboBox
                var subjects = await _db.GetSubjects();

                if (SubjectCombo != null) SubjectCombo.ItemsSource = subjects;     // Форма оценок
                if (SchedSubjCombo != null) SchedSubjCombo.ItemsSource = subjects; // Конструктор расписания
                if (TaskSubjCombo != null) TaskSubjCombo.ItemsSource = subjects;   // Форма заданий


                // 3. РАСПИСАНИЕ
                // Если студент — только его группа, если админ/учитель — всё
                if (role == "student")
                {
                    ScheduleList.ItemsSource = await _db.GetSchedule(userGroup);
                }
                else
                {
                    ScheduleList.ItemsSource = await _db.GetSchedule();
                }


                // 4. ЗАДАНИЯ
                // Если студент — только его группа, если админ/учитель — всё
                // Внутри LoadData() найди кусок с заданиями:
                if (role == "student")
                {
                    string studentGroup = profile.student_group;

                    // ПРОВЕРКА: Если группа пустая в профиле, задания не найдутся
                    if (string.IsNullOrEmpty(studentGroup))
                    {
                        MessageBox.Show("Ошибка: У вашего профиля не указана учебная группа!");
                    }

                    var tasks = await _db.GetTasks(studentGroup);
                    TasksList.ItemsSource = tasks;
                }

                // 5. ДАННЫЕ ДЛЯ ПРЕПОДАВАТЕЛЯ И АДМИНИСТРАТОРА
                if (role == "admin" || role == "teacher")
                {
                    // Список студентов (нужен обоим для выставления оценок)
                    var students = await _db.GetOnlyStudents();
                    if (StudentCombo != null) StudentCombo.ItemsSource = students;

                    // --- ИСПРАВЛЕНИЕ ТУТ: Группы для заданий должны видеть ОБА ---
                    if (TaskGroupBox != null)
                    {
                        TaskGroupBox.ItemsSource = collegeGroups;
                    }

                    // Специфические данные только для АДМИНА
                    if (role == "admin")
                    {
                        // Конструктор расписания видит только админ
                        if (SchedGroupBox != null) SchedGroupBox.ItemsSource = collegeGroups;

                        // Таблицы всей БД видит только админ
                        if (AllProfilesGrid != null) AllProfilesGrid.ItemsSource = await _db.GetAllProfiles();
                        if (AllGradesGrid != null) AllGradesGrid.ItemsSource = await _db.GetAllGradesAdmin();
                        if (AllSubjectsGrid != null) AllSubjectsGrid.ItemsSource = subjects;
                    }
                }


                // 6. ДАННЫЕ ДЛЯ СТУДЕНТА (Личные оценки и средний балл)
                if (role == "student")
                {
                    var myGrades = await _db.GetMyGrades();
                    if (MyGradesGrid != null) MyGradesGrid.ItemsSource = myGrades;

                    // Расчет среднего балла
                    if (myGrades != null && myGrades.Count > 0)
                    {
                        double sum = 0;
                        foreach (var g in myGrades)
                        {
                            sum += g.Score;
                        }
                        double avg = sum / myGrades.Count;

                        // Выводим результат в текстовый блок (например, 4.5)
                        if (AverageScoreText != null) AverageScoreText.Text = avg.ToString("F1");
                    }
                    else
                    {
                        if (AverageScoreText != null) AverageScoreText.Text = "0.0";
                    }
                }
            }
            catch (Exception ex)
            {
                // Вывод ошибки в окно отладки Visual Studio (внизу), чтобы не мешать пользователю
                System.Diagnostics.Debug.WriteLine("Ошибка LoadData: " + ex.Message);
            }
        }

        private void Nav_Click(object sender, RoutedEventArgs e)
        {
            if (!(sender is Button btn)) return;

            // Получаем текст кнопки и очищаем его от лишних пробелов
            string btnText = btn.Content.ToString().Trim();
            var role = SupabaseDataService.CurrentProfile?.Role;

            // 1. Скрываем абсолютно все контентные сетки (Views)
            ViewSchedule.Visibility = Visibility.Collapsed;
            ViewAddGrades.Visibility = Visibility.Collapsed;
            ViewTasks.Visibility = Visibility.Collapsed;
            ViewMyGrades.Visibility = Visibility.Collapsed;
            ViewEditSchedule.Visibility = Visibility.Collapsed;
            if (ViewDatabaseExplorer != null) ViewDatabaseExplorer.Visibility = Visibility.Collapsed;

            // 2. Включаем нужную сетку на основе текста кнопки
            if (btnText.Contains("Расписание") && !btnText.Contains("Управление"))
            {
                ViewSchedule.Visibility = Visibility.Visible;
                PageTitle.Text = "Расписание занятий";
            }
            else if (btnText.Contains("Задания"))
            {
                ViewTasks.Visibility = Visibility.Visible;
                // Меняем заголовок в зависимости от роли
                PageTitle.Text = (role == "student") ? "Мои учебные задания" : "Управление заданиями";
            }
            else if (btnText.Contains("оценки") && !btnText.Contains("Мои"))
            {
                ViewAddGrades.Visibility = Visibility.Visible;
                PageTitle.Text = "Выставление оценок";
            }
            else if (btnText.Contains("Мои оценки"))
            {
                ViewMyGrades.Visibility = Visibility.Visible;
                PageTitle.Text = "Моя успеваемость";
            }
            else if (btnText.Contains("Управление расписанием"))
            {
                ViewEditSchedule.Visibility = Visibility.Visible;
                PageTitle.Text = "Конструктор расписания";
            }
            else if (btnText.Contains("БД") || btnText.Contains("Пользователи"))
            {
                if (ViewDatabaseExplorer != null)
                {
                    ViewDatabaseExplorer.Visibility = Visibility.Visible;
                    LoadAdminDBView();
                }
                PageTitle.Text = "Просмотр базы данных";
            }
        }

       
        private async void LoadAdminDBView()
        {
            try
            {
                // 1. Меняем заголовок, чтобы админ видел, что идет загрузка
                PageTitle.Text = "Обновление таблиц базы данных...";

                // 2. Запускаем все запросы к Supabase одновременно для экономии времени
                var profilesTask = _db.GetAllProfiles();
                var gradesTask = _db.GetAllGradesAdmin();
                var subjectsTask = _db.GetSubjects();

                // 3. Ждем завершения всех трех задач
                await Task.WhenAll(profilesTask, gradesTask, subjectsTask);

                // 4. Получаем результаты
                var allProfiles = await profilesTask;
                var allGrades = await gradesTask;
                var allSubjects = await subjectsTask;

                // 5. Привязываем данные к таблицам (DataGrid) в XAML
                // Проверяем на null, чтобы избежать ошибок, если элементы еще не созданы
                if (AllProfilesGrid != null)
                {
                    AllProfilesGrid.ItemsSource = allProfiles;
                }

                if (AllGradesGrid != null)
                {
                    AllGradesGrid.ItemsSource = allGrades;
                }

                if (AllSubjectsGrid != null)
                {
                    AllSubjectsGrid.ItemsSource = allSubjects;
                }

                // 6. Возвращаем нормальный заголовок страницы
                PageTitle.Text = "Системный обозреватель БД";
            }
            catch (Exception ex)
            {
                // Если база недоступна или произошла ошибка связи
                MessageBox.Show("Ошибка при загрузке таблиц БД: " + ex.Message,
                                "Ошибка данных", MessageBoxButton.OK, MessageBoxImage.Error);

                PageTitle.Text = "Ошибка загрузки данных";
            }
        }

        private async void SaveGrade_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var s = (Profile)StudentCombo.SelectedItem;
                var sub = (Subject)SubjectCombo.SelectedItem;
                await _db.AddGrade(s.Id, sub.Id, int.Parse(ScoreBox.Text));
                MessageBox.Show("Готово!"); LoadData();
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private async void AddSchedule_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var sub = (Subject)SchedSubjCombo.SelectedItem;
                await _db.AddSchedule(sub.Name, SchedDayBox.Text, SchedTimeBox.Text, SchedRoomBox.Text, SchedGroupBox.Text);
                MessageBox.Show("Добавлено!"); LoadData();
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private async void AddTask_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var sub = (Subject)TaskSubjCombo.SelectedItem;
                string group = TaskGroupBox.SelectedItem?.ToString(); // Берем из комбобокса

                if (sub == null || string.IsNullOrEmpty(group) || string.IsNullOrEmpty(TaskTitleBox.Text))
                {
                    MessageBox.Show("Заполните все поля!"); return;
                }

                // В базе данных мы должны хранить ID предмета в колонке subject_id (если ты так сделал в SQL)
                // Но если в SQL ты сделал колонку subject_name (текст), тогда:
                await _db.AddTask(sub.Name, group, TaskTitleBox.Text, TaskDescBox.Text, TaskDatePicker.SelectedDate);

                MessageBox.Show("Задание добавлено!");
                LoadData(); // Обновляем список
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void Logout_Click(object sender, RoutedEventArgs e) { new LoginWindow().Show(); this.Close(); }
    }
}
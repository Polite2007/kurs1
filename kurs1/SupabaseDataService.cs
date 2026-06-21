using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace kurs1
{
    public class SupabaseDataService
    {
        private const string BaseUrl = "https://kyqroscryerffhvglfpk.supabase.co";
        private const string ApiKey = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6Imt5cXJvc2NyeWVyZmZodmdsZnBrIiwicm9sZSI6ImFub24iLCJpYXQiOjE3ODA0NDMxMDgsImV4cCI6MjA5NjAxOTEwOH0.-AkFS6ePqAQQkykwdO-mzGfgWKOYMsMW0X7nzPsZKwk";
        private static readonly HttpClient client = new HttpClient();

        public static Profile CurrentProfile { get; set; }

        public SupabaseDataService()
        {
            if (client.DefaultRequestHeaders.Contains("apikey")) return;
            client.DefaultRequestHeaders.Add("apikey", ApiKey);
            client.DefaultRequestHeaders.Add("Authorization", $"Bearer {ApiKey}");
        }

        public async Task Register(string email, string password, string role, string fullName, string group = null, int? year = null)
        {
            var payload = new
            {
                email = email,
                password = password,
                data = new
                {
                    role = role,
                    full_name = fullName, // Передаем ФИО
                    student_group = group,
                    grade_level = year
                }
            };

            var json = JsonConvert.SerializeObject(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await client.PostAsync($"{BaseUrl}/auth/v1/signup", content);
            if (!response.IsSuccessStatusCode) throw new Exception(await response.Content.ReadAsStringAsync());
        }

        public async Task Login(string email, string password)
        {
            var json = JsonConvert.SerializeObject(new { email, password });
            var response = await client.PostAsync($"{BaseUrl}/auth/v1/token?grant_type=password", new StringContent(json, Encoding.UTF8, "application/json"));

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync();
                throw new Exception("Неверный логин или пароль");
            }

            var auth = JsonConvert.DeserializeObject<AuthResponse>(await response.Content.ReadAsStringAsync());
            client.DefaultRequestHeaders.Remove("Authorization");
            client.DefaultRequestHeaders.Add("Authorization", $"Bearer {auth.AccessToken}");

            // Получаем профиль
            var profileRes = await client.GetStringAsync($"{BaseUrl}/rest/v1/profiles?id=eq.{ParseJwtId(auth.AccessToken)}&select=*");
            var profiles = JsonConvert.DeserializeObject<List<Profile>>(profileRes);

            // ПРОВЕРКА: Если профиль не найден (например, старый юзер без записи в таблице)
            if (profiles == null || profiles.Count == 0)
            {
                throw new Exception("Ваш аккаунт найден, но профиль в таблице 'profiles' отсутствует. Зарегистрируйте нового пользователя.");
            }

            CurrentProfile = profiles[0];
        }

        private string ParseJwtId(string token)
        {
            var parts = token.Split('.');
            var payload = Encoding.UTF8.GetString(Convert.FromBase64String(parts[1].PadRight(parts[1].Length + (parts[1].Length % 4 == 0 ? 0 : (4 - parts[1].Length % 4)), '=')));
            var dict = JsonConvert.DeserializeObject<Dictionary<string, object>>(payload);
            return dict["sub"].ToString();
        }

        public async Task<List<Student>> GetStudents() => JsonConvert.DeserializeObject<List<Student>>(await client.GetStringAsync($"{BaseUrl}/rest/v1/students?select=*"));
        public async Task<List<Subject>> GetSubjects() => JsonConvert.DeserializeObject<List<Subject>>(await client.GetStringAsync($"{BaseUrl}/rest/v1/subjects?select=*"));
        public async Task<List<Schedule>> GetSchedule(string groupName = null)
        {
            try
            {
                // Базовый URL
                string url = $"{BaseUrl}/rest/v1/schedule?select=*";

                // Если передана группа, добавляем фильтрацию по колонке target_group
                if (!string.IsNullOrEmpty(groupName))
                {
                    // Используем Uri.EscapeDataString на случай спецсимволов в названии группы
                    url += $"&target_group=eq.{Uri.EscapeDataString(groupName)}";
                }

                var res = await client.GetStringAsync(url);
                return JsonConvert.DeserializeObject<List<Schedule>>(res);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Ошибка запроса расписания: " + ex.Message);
                return new List<Schedule>();
            }
        }
        public async Task<List<Grade>> GetMyGrades()
        {
            // Мы просим: "дай все поля из оценок (*) и из связанной таблицы subjects поле name"
            var response = await client.GetStringAsync($"{BaseUrl}/rest/v1/grades?student_id=eq.{CurrentProfile.Id}&select=*,subjects(name)");
            return JsonConvert.DeserializeObject<List<Grade>>(response);
        }

        // Проверь, чтобы было ровно 5 параметров в скобках
        public async Task AddSchedule(string sub, string day, string time, string room, string group)
        {
            var json = JsonConvert.SerializeObject(new
            {
                subject_name = sub,
                day_of_week = day,
                lesson_time = time,
                classroom = room,
                target_group = group // Важно, чтобы это имя совпадало с колонкой в БД
            });

            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await client.PostAsync($"{BaseUrl}/rest/v1/schedule", content);

            if (!response.IsSuccessStatusCode)
            {
                var err = await response.Content.ReadAsStringAsync();
                throw new Exception("Ошибка БД: " + err);
            }
        }

        public async Task AddGrade(string sId, string subId, int score)
        {
            var json = JsonConvert.SerializeObject(new { student_id = sId, subject_id = subId, score = score });
            await client.PostAsync($"{BaseUrl}/rest/v1/grades", new StringContent(json, Encoding.UTF8, "application/json"));
        }
        public async Task<List<Profile>> GetOnlyStudents()
        {
            try
            {
                // Убедись, что BaseUrl не заканчивается на '/', иначе будет //rest/v1
                string url = $"{BaseUrl.TrimEnd('/')}/rest/v1/profiles?role=eq.student&select=*";

                var response = await client.GetAsync(url);

                // Если сервер ответил ошибкой (например, 404 или 500), мы узнаем об этом сразу
                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync();
                return JsonConvert.DeserializeObject<List<Profile>>(json);
            }
            catch (Exception ex)
            {
                // Это поможет понять, если проблема в URL или сети
                throw new Exception("Ошибка сети при получении студентов: " + ex.Message);
            }
        }
        // Получить вообще все профили (админы, учителя, студенты)
        public async Task<List<Profile>> GetAllProfiles()
        {
            var response = await client.GetStringAsync($"{BaseUrl}/rest/v1/profiles?select=*");
            return JsonConvert.DeserializeObject<List<Profile>>(response);
        }

        // Получить все оценки всех студентов с названиями предметов и именами студентов
        public async Task<List<Grade>> GetAllGradesAdmin()
        {
            // Магия Supabase: тянем данные из 3-х таблиц одной строкой
            // select=*,subjects(name),profiles(full_name)
            var url = $"{BaseUrl}/rest/v1/grades?select=*,subjects(name),profiles(full_name)";
            var response = await client.GetStringAsync(url);
            return JsonConvert.DeserializeObject<List<Grade>>(response);
        }

        // Получить задания (если передана группа — только для неё)
        public async Task<List<TaskEntry>> GetTasks(string groupName = null)
        {
            try
            {
                // Самый простой запрос: берем всё из таблицы tasks
                string url = $"{BaseUrl.TrimEnd('/')}/rest/v1/tasks?select=*";

                if (!string.IsNullOrEmpty(groupName))
                {
                    // Фильтр: target_group равно названию группы студента
                    // Trim() убирает случайные пробелы
                    url += $"&target_group=eq.{Uri.EscapeDataString(groupName.Trim())}";
                }

                var response = await client.GetStringAsync(url);

                // Отладка: выведет в окно "Вывод" (Output) внизу VS, что прислала база
                System.Diagnostics.Debug.WriteLine($"ГРУППА СТУДЕНТА: {groupName}");
                System.Diagnostics.Debug.WriteLine($"ОТВЕТ БАЗЫ: {response}");

                return JsonConvert.DeserializeObject<List<TaskEntry>>(response) ?? new List<TaskEntry>();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("ОШИБКА GET_TASKS: " + ex.Message);
                return new List<TaskEntry>();
            }
        }

        // Добавить задание
        public async Task AddTask(string subject, string group, string title, string desc, DateTime? due)
        {
            var data = new
            {
                subject_name = subject,
                target_group = group,
                title = title,
                description = desc,
                due_date = due
            };
            await client.PostAsync($"{BaseUrl}/rest/v1/tasks", new StringContent(JsonConvert.SerializeObject(data), Encoding.UTF8, "application/json"));
        }
    }

}
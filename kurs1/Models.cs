using Newtonsoft.Json;
using System;

namespace kurs1
{
    public class Student
    {
        [JsonProperty("id")] public string Id { get; set; }
        [JsonProperty("full_name")] public string FullName { get; set; }
        [JsonProperty("grade_level")] public int GradeLevel { get; set; }
        public override string ToString() => $"{FullName} ({GradeLevel} класс)";
    }

    public class Subject
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("name")] // Проверь, чтобы было маленькими буквами в кавычках!
        public string Name { get; set; }
    }

    public class Grade
    {
        [JsonProperty("score")] public int Score { get; set; }
        [JsonProperty("created_at")] public DateTime CreatedAt { get; set; }

        // Для имени предмета
        [JsonProperty("subjects")] public Subject SubjectDetails { get; set; }
        public string SubjectName => SubjectDetails?.Name ?? "—";

        // ДЛЯ ИМЕНИ СТУДЕНТА (Нужно для админа)
        [JsonProperty("profiles")] public Profile StudentDetails { get; set; }
        public string StudentName => StudentDetails?.FullName ?? "Удаленный пользователь";
    }

    public class AuthResponse
    {
        [JsonProperty("access_token")] public string AccessToken { get; set; }
    }
    public class Profile
    {
        [JsonProperty("id")] public string Id { get; set; }
        [JsonProperty("role")] public string Role { get; set; }
        [JsonProperty("email")] public string Email { get; set; }
        [JsonProperty("full_name")] public string FullName { get; set; } // Добавь это
        [JsonProperty("student_group")] public string student_group { get; set; }
        [JsonProperty("grade_level")] public int? grade_level { get; set; }
    }

    public class Schedule
    {
        [JsonProperty("id")] public string Id { get; set; }
        [JsonProperty("subject_name")] public string SubjectName { get; set; }
        [JsonProperty("day_of_week")] public string DayOfWeek { get; set; }
        [JsonProperty("lesson_time")] public string LessonTime { get; set; }
        [JsonProperty("classroom")] public string Classroom { get; set; }
        [JsonProperty("target_group")] public string TargetGroup { get; set; } // Важно для отображения группы
    }

    public class TaskEntry
    {
        [JsonProperty("id")] public string Id { get; set; }
        [JsonProperty("title")] public string Title { get; set; }
        [JsonProperty("description")] public string Description { get; set; }
        [JsonProperty("target_group")] public string TargetGroup { get; set; }
        [JsonProperty("due_date")] public DateTime? DueDate { get; set; }

        // Важно: имя должно совпадать с колонкой в SQL (subject_name)
        [JsonProperty("subject_name")]
        public string SubjectName { get; set; }

        public string DueDateDisplay => DueDate?.ToString("dd.MM.yyyy") ?? "Без срока";
    }
}
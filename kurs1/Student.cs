using Newtonsoft.Json;

namespace StudentJournal
{
    public class Student
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("full_name")]
        public string FullName { get; set; }

        [JsonProperty("grade_level")]
        public int GradeLevel { get; set; }

        // Для отображения в списке
        public override string ToString() => $"{FullName} ({GradeLevel} класс)";
    }
}
namespace KirikkaleTenisAkademi.Web.Models;

public class StudentLessonDto
{
    public int Id { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string Type { get; set; } = "Private";
    public string Title { get; set; } = string.Empty;
}

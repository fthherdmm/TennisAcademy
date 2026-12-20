namespace KirikkaleTenisAkademi.Web.Models;

public class CoachManualBookingDto
{
    public string StudentId { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    /// <summary>"Private" ya da "Group"</summary>
    public string Type { get; set; } = "Private";
    public string? Title { get; set; }
}

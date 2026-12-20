namespace KirikkaleTenisAkademi.Web.Models;

public class AdminStatsDto
{
    public int TotalStudents { get; set; }
    public int TotalCoaches { get; set; }
    public int LessonsNext7Days { get; set; }
    public int PacketsThisMonth { get; set; }
    public decimal RevenueThisMonth { get; set; }
}

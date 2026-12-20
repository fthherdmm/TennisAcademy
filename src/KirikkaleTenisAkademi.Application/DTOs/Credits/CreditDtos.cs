namespace KirikkaleTenisAkademi.Application.DTOs.Credits
{
    public class LoadPacketRequest
    {
        public string StudentId { get; set; } = string.Empty;
        public int PacketId { get; set; }
        public string? Note { get; set; }
    }

    public class MakeupCreditRequest
    {
        public string StudentId { get; set; } = string.Empty;
        /// <summary>"Private" ya da "Group"</summary>
        public string CreditType { get; set; } = "Private";
        public int Amount { get; set; } = 1;
        public string? Note { get; set; }
    }

    public class AdjustCreditRequest
    {
        public string StudentId { get; set; } = string.Empty;
        public string CreditType { get; set; } = "Private";
        /// <summary>Pozitif ya da negatif olabilir.</summary>
        public int Amount { get; set; }
        public string? Note { get; set; }
    }

    public class CreditTransactionDto
    {
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public string StudentId { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string CreditType { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public int Amount { get; set; }
        public int BalanceAfter { get; set; }
        public string PerformedByName { get; set; } = string.Empty;
        public string? PacketName { get; set; }
        public decimal? PacketPrice { get; set; }
        public string? Note { get; set; }
    }

    public class CreditBalanceDto
    {
        public int LessonCredits { get; set; }
        public int GroupCredits { get; set; }
    }

    public class StudentCreditSummaryDto
    {
        public string StudentId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public int LessonCredits { get; set; }
        public int GroupCredits { get; set; }
    }
}

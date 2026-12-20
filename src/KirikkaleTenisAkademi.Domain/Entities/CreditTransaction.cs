using KirikkaleTenisAkademi.Domain.Common;
using KirikkaleTenisAkademi.Domain.Enums;

namespace KirikkaleTenisAkademi.Domain.Entities
{
    /// <summary>
    /// Öğrenci kredi bakiyesindeki her değişikliğin kaydı.
    /// Bakiye AppUser üzerinde tutulur; bu tablo "kim, kime, ne zaman, neden" sorusunu yanıtlar.
    /// </summary>
    public class CreditTransaction : BaseEntity
    {
        public string StudentId { get; set; } = string.Empty;
        public AppUser? Student { get; set; }

        public LessonType CreditType { get; set; }
        public CreditTransactionType Type { get; set; }

        /// <summary>Pozitif: yükleme/iade, negatif: kullanım/düşüm.</summary>
        public int Amount { get; set; }
        public int BalanceAfter { get; set; }

        /// <summary>İşlemi yapan kullanıcı (koç, admin ya da öğrencinin kendisi).</summary>
        public string? PerformedByUserId { get; set; }
        public string PerformedByName { get; set; } = string.Empty;

        // Paket yüklemelerinde, paketin o günkü adı ve fiyatı saklanır.
        public int? LessonPacketId { get; set; }
        public string? PacketName { get; set; }
        public decimal? PacketPrice { get; set; }

        public string? Note { get; set; }
    }
}

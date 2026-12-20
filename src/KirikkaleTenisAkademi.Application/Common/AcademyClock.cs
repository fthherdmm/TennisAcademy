namespace KirikkaleTenisAkademi.Application.Common
{
    /// <summary>
    /// Akademi saati (Türkiye, sabit UTC+3). Veritabanında ve API'de tüm zamanlar UTC tutulur;
    /// ekranda gösterilen ve kullanıcının seçtiği saatler akademi saatidir. Tarayıcının saat dilimine güvenilmez.
    /// </summary>
    public static class AcademyClock
    {
        public static readonly TimeSpan Offset = TimeSpan.FromHours(3);

        /// <summary>Şu an, akademi saatiyle.</summary>
        public static DateTime Now => DateTime.UtcNow + Offset;

        /// <summary>UTC değeri akademi saatine çevirir.</summary>
        public static DateTime ToLocal(DateTime utc) =>
            DateTime.SpecifyKind(utc + Offset, DateTimeKind.Unspecified);

        /// <summary>Akademi saatindeki değeri UTC'ye çevirir.</summary>
        public static DateTime ToUtc(DateTime academyLocal) =>
            DateTime.SpecifyKind(academyLocal - Offset, DateTimeKind.Utc);

        /// <summary>
        /// API'ye gelen bir zamanı UTC'ye indirger: UTC ise olduğu gibi, saat dilimi bilgisi taşıyorsa çevrilerek,
        /// hiçbir bilgi taşımıyorsa akademi saati kabul edilerek.
        /// </summary>
        public static DateTime NormalizeToUtc(DateTime value) => value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => ToUtc(value)
        };
    }
}

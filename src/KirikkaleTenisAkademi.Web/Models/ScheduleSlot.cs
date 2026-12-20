namespace KirikkaleTenisAkademi.Web.Models
{
    public enum SlotKind
    {
        /// <summary>Özel ders</summary>
        Lesson,
        /// <summary>Grup dersi</summary>
        Group,
        /// <summary>Eğitmenin kapattığı saat</summary>
        Blocked,
        /// <summary>Kural gereği seçilemeyen saat (geçmiş, çok yakın, ders arası boşluk)</summary>
        Off
    }

    /// <summary>Haftalık takvimde dolu bir saatin gösterimi. Anahtar akademi saatiyle tam saattir.</summary>
    public record ScheduleSlot(SlotKind Kind, string Label, int? RecordId = null);
}

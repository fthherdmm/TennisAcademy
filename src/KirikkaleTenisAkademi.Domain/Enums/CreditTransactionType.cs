namespace KirikkaleTenisAkademi.Domain.Enums;

public enum CreditTransactionType
{
    PacketLoad = 1,     // Koçtan/akademiden satın alınan paket yüklendi
    Makeup = 2,         // Telafi kredisi
    Adjustment = 3,     // Yönetici düzeltmesi (+/-)
    Booking = 4,        // Rezervasyon nedeniyle düşüldü
    Refund = 5          // İptal nedeniyle iade edildi
}

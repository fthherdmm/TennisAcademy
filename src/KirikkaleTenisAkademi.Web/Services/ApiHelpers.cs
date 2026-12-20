using System.Text.Json;

namespace KirikkaleTenisAkademi.Web.Services
{
    public static class ApiHelpers
    {
        /// <summary>
        /// Başarısız bir API yanıtından kullanıcıya gösterilebilecek mesajı çıkarır.
        /// API düz metin ya da { message: "..." } döndürebilir.
        /// </summary>
        public static async Task<string> ReadErrorAsync(this HttpResponseMessage response, string fallback = "İşlem tamamlanamadı. Lütfen tekrar deneyin.")
        {
            if ((int)response.StatusCode == 403) return "Bu işlem için yetkiniz yok.";
            // 401: API bir açıklama gönderdiyse (ör. giriş ekranı) o gösterilir; boşsa oturum düşmüştür.
            if ((int)response.StatusCode == 401) fallback = "Oturumunuz sona ermiş. Lütfen tekrar giriş yapın.";

            string body;
            try { body = (await response.Content.ReadAsStringAsync()).Trim(); }
            catch { return fallback; }

            if (string.IsNullOrEmpty(body)) return fallback;

            if (body.StartsWith("{") || body.StartsWith("["))
            {
                try
                {
                    using var doc = JsonDocument.Parse(body);
                    if (doc.RootElement.ValueKind == JsonValueKind.Object)
                    {
                        if (doc.RootElement.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.String)
                            return message.GetString() ?? fallback;

                        // ASP.NET doğrulama hataları: { errors: { Alan: ["mesaj"] } }
                        if (doc.RootElement.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
                        {
                            foreach (var field in errors.EnumerateObject())
                                foreach (var item in field.Value.EnumerateArray())
                                    return item.GetString() ?? fallback;
                        }
                    }
                }
                catch { /* gövde JSON değil */ }
                return fallback;
            }

            // Düz metin gövdeler tırnak içinde gelebilir.
            return body.Trim('"');
        }

        /// <summary>Başarılı yanıttaki { message } alanını okur.</summary>
        public static async Task<string> ReadMessageAsync(this HttpResponseMessage response, string fallback)
        {
            try
            {
                using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                if (doc.RootElement.ValueKind == JsonValueKind.Object
                    && doc.RootElement.TryGetProperty("message", out var message)
                    && message.ValueKind == JsonValueKind.String)
                    return message.GetString() ?? fallback;
            }
            catch { }
            return fallback;
        }
    }

    /// <summary>Türkçe gün/ay adları ve ortak biçimler (tarayıcı kültürüne bağlı kalmamak için).</summary>
    public static class Tr
    {
        private static readonly string[] DaysShort = { "Paz", "Pzt", "Sal", "Çar", "Per", "Cum", "Cmt" };
        private static readonly string[] DaysLong = { "Pazar", "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi" };
        private static readonly string[] MonthsShort = { "Oca", "Şub", "Mar", "Nis", "May", "Haz", "Tem", "Ağu", "Eyl", "Eki", "Kas", "Ara" };
        private static readonly string[] MonthsLong = { "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran", "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık" };

        public static string DayShort(DateTime d) => DaysShort[(int)d.DayOfWeek];
        public static string DayLong(DateTime d) => DaysLong[(int)d.DayOfWeek];
        public static string MonthShort(DateTime d) => MonthsShort[d.Month - 1];
        public static string MonthLong(DateTime d) => MonthsLong[d.Month - 1];

        /// <summary>"23 Aralık Çarşamba"</summary>
        public static string LongDate(DateTime d) => $"{d.Day} {MonthLong(d)} {DayLong(d)}";
        /// <summary>"23 Ara 2026"</summary>
        public static string ShortDate(DateTime d) => $"{d.Day} {MonthShort(d)} {d.Year}";
        /// <summary>"23 Ara 2026, 14:30"</summary>
        public static string DateTimeText(DateTime d) => $"{ShortDate(d)}, {d:HH:mm}";
        public static string Money(decimal value) => value.ToString("#,##0", System.Globalization.CultureInfo.GetCultureInfo("tr-TR")) + " ₺";
        public static string Initials(string? name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "?";
            var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length == 1 ? parts[0][..1] : parts[0][..1] + parts[^1][..1];
        }
    }
}

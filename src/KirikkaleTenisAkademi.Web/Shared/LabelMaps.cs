namespace KirikkaleTenisAkademi.Web.Shared
{
    /// <summary>API'den İngilizce enum adı olarak gelen değerlerin Türkçe karşılıkları.</summary>
    public static class LabelMaps
    {
        public static readonly (string Value, string Label)[] Levels =
        {
            ("Beginner", "Başlangıç"), ("Intermediate", "Orta"), ("Advanced", "İleri"), ("Pro", "Turnuva oyuncusu")
        };
        public static readonly (string Value, string Label)[] Hands = { ("Right", "Sağ"), ("Left", "Sol") };
        public static readonly (string Value, string Label)[] Backhands = { ("OneHanded", "Tek el"), ("TwoHanded", "Çift el") };

        public static string Level(string? value) => Find(Levels, value);
        public static string Hand(string? value) => Find(Hands, value);
        public static string Backhand(string? value) => Find(Backhands, value);

        public static string Role(IEnumerable<string>? roles)
        {
            var list = roles?.ToList() ?? new();
            return list.Contains("Admin") ? "Yönetici" : list.Contains("Coach") ? "Eğitmen" : list.Contains("Student") ? "Öğrenci" : "—";
        }

        private static string Find((string Value, string Label)[] map, string? value)
        {
            foreach (var (v, label) in map) if (v == value) return label;
            return string.IsNullOrEmpty(value) ? "—" : value;
        }
    }
}

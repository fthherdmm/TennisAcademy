using System.Net.Http.Json;
using KirikkaleTenisAkademi.Web.Models;

namespace KirikkaleTenisAkademi.Web.Services
{
    /// <summary>
    /// Giriş yapan öğrencinin kredi bakiyesi. Menüdeki rozetler ve sayfalar aynı kaynağı kullanır;
    /// bakiye değiştiren her işlemden sonra RefreshAsync çağrılır.
    /// </summary>
    public class CreditState
    {
        private readonly HttpClient _http;

        public CreditState(HttpClient http) => _http = http;

        public int LessonCredits { get; private set; }
        public int GroupCredits { get; private set; }
        public string FirstName { get; private set; } = "";
        public string FullName { get; private set; } = "";
        public bool Loaded { get; private set; }

        public event Action? Changed;

        public async Task RefreshAsync()
        {
            try
            {
                var profile = await _http.GetFromJsonAsync<UserProfileDto>("api/Auth/profile");
                if (profile == null) return;
                LessonCredits = profile.LessonCredits;
                GroupCredits = profile.GroupCredits;
                FirstName = profile.FirstName;
                FullName = $"{profile.FirstName} {profile.LastName}".Trim();
                Loaded = true;
                Changed?.Invoke();
            }
            catch
            {
                // Oturum düşmüş ya da ağ hatası: mevcut değerler korunur.
            }
        }

        public void Clear()
        {
            LessonCredits = 0;
            GroupCredits = 0;
            FirstName = "";
            FullName = "";
            Loaded = false;
            Changed?.Invoke();
        }
    }
}

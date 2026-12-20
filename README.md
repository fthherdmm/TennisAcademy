<br />
<div align="center">
  <a href="https://winnertenis.com">
  </a>

  <h1 align="center">Winner Tenis - Kort Rezervasyon Sistemi</h1>

  <p align="center">
    Kırıkkale Winner Tenis Kulübü için geliştirilmiş; modern, hızlı ve güvenli kort rezervasyon yönetim platformu.
    <br />
    <a href="https://winnertenis.com"><strong>Canlı Projeyi Görüntüle »</strong></a>
    <br />
  </p>
</div>

<div align="center">

![.NET](https://img.shields.io/badge/.NET_Core-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![Blazor](https://img.shields.io/badge/Blazor-512BD4?style=for-the-badge&logo=blazor&logoColor=white)
![C#](https://img.shields.io/badge/C%23-239120?style=for-the-badge&logo=c-sharp&logoColor=white)
![MSSQL](https://img.shields.io/badge/MSSQL-CC2927?style=for-the-badge&logo=microsoft-sql-server&logoColor=white)
![Cloudflare](https://img.shields.io/badge/Cloudflare-F38020?style=for-the-badge&logo=Cloudflare&logoColor=white)

</div>

---

## 📋 Proje Hakkında

**Winner Tenis**, tenis severlerin kort rezervasyonlarını kolayca yapabilmesi ve kulüp yönetiminin tüm süreçleri dijital ortamda takip edebilmesi için tasarlanmış kapsamlı bir web uygulamasıdır. 

Proje, **Blazor WebAssembly** teknolojisi kullanılarak Single Page Application (SPA) mimarisinde geliştirilmiş olup, arka planda **ASP.NET Core Web API** ile güçlü bir RESTful servis mimarisine sahiptir. Güvenlik altyapısı **Cloudflare** ve **SSL** ile güçlendirilmiştir.

### 🚀 Öne Çıkan Özellikler

* **📅 Takvimden rezervasyon:** Öğrenci eğitmenini seçer, haftalık takvimden uygun saati ayırır. Dersler 1 saattir (09:00–22:00); rezervasyon ve iptal ders saatine en az 12 saat kala yapılabilir.
* **💳 Kredi sistemi:** Özel ders ve grup dersi için ayrı kredi bakiyesi. Her rezervasyon 1 kredi kullanır, iptalde kredi iade edilir.
* **🤝 Akademiden paket satışı:** Online ödeme yoktur. Öğrenci paketi akademide eğitmenden satın alır; eğitmen (ya da yönetici) paketi seçerek krediyi öğrencinin hesabına yükler.
* **🧾 Kredi hareket defteri:** Her yükleme, telafi, düzeltme, rezervasyon ve iade; kimin yaptığı, tutarı ve işlem sonrası bakiyesiyle kaydedilir. Öğrenci kendi hareketlerini, eğitmen kendi yüklemelerini, yönetici tümünü görür.
* **🧑‍🏫 Eğitmen paneli:** Haftalık takvim, saat kapatma, öğrenci adına ders ekleme, telafi kredisi, öğrenci bilgileri ve maç kayıtları.
* **🛠️ Yönetici paneli:** Kullanıcılar, paketler (fiyat, satışta/pasif), eğitmen ekleme, aylık satış özeti ve tüm kredi hareketleri.
* **📱 Mobil uyumlu:** Telefonda alt gezinme çubuğu ve gün bazlı takvim.
* **🛡️ Güvenlik:** JWT tabanlı kimlik doğrulama, rol bazlı yetkilendirme, Cloudflare ve HTTPS.

---

## 📷 Ekran Görüntüleri

| Ana Sayfa | Rezervasyon Ekranı |
|:---:|:---:|
| <img src="screenshots/home.png" alt="Ana Sayfa" width="400"> | <img src="screenshots/calendar.png" alt="Takvim" width="400"> |

| Admin Paneli |
|:---:|
| <img src="screenshots/admin.png" alt="Admin" width="400"> |

| Kredi Yükleme |
|:---:|
| <img src="screenshots/credit-load.png" alt="Kredi yükleme" width="400"> |

---

## 🛠️ Kullanılan Teknolojiler

Bu proje aşağıdaki teknoloji yığını (tech stack) kullanılarak geliştirilmiştir:

### Frontend (İstemci)
* **Framework:** Blazor WebAssembly (WASM) + MudBlazor
* **Dil:** C# / Razor / HTML5 / CSS3
* **HTTP Client:** Axios benzeri .NET HttpClient yapısı

### Backend (Sunucu)
* **Framework:** ASP.NET Core 9.0 Web API
* **Veritabanı:** Microsoft SQL Server (MSSQL)
* **ORM:** Entity Framework Core (Code First yaklaşımı)
* **Auth:** JWT (JSON Web Token) Bearer Authentication

### DevOps & Altyapı
* **Hosting:** IIS (Windows Server)
* **CDN & DNS:** Cloudflare
* **SSL:** Let's Encrypt & Cloudflare Universal SSL

---

## ⚙️ Kurulum ve Yapılandırma

API aşağıdaki ayarları bekler (ortam değişkeni, user-secrets ya da `appsettings`):

| Anahtar | Açıklama |
|---|---|
| `ConnectionStrings:DefaultConnection` | SQL Server bağlantı cümlesi |
| `JwtSettings:Secret` | En az 32 karakterlik imza anahtarı. Tanımlı değilse API açılmaz. |
| `JwtSettings:Issuer`, `JwtSettings:Audience` | JWT bilgileri |
| `EmailSettings:SmtpServer`, `Port`, `SenderEmail`, `SenderName`, `Password` | E-posta doğrulama ve şifre sıfırlama için SMTP bilgileri. Port 465 ise doğrudan SSL, diğer portlarda (ör. 587) STARTTLS kullanılır. Kullanıcı adı gönderen adresten farklıysa `EmailSettings:UserName` verilebilir. |
| `Seed:AdminPassword` | İsteğe bağlı. Sistemde hiç yönetici yoksa ilk yönetici bu şifreyle oluşturulur (`Seed:AdminEmail`, varsayılan `admin@tenis.com`). |
| `Cors:AllowedOrigins` | İsteğe bağlı. Ek izinli istemci adresleri (dizi). |

Veritabanı migration'ları API açılışında otomatik uygulanır.

---

## 📞 İletişim

**Geliştirici:** [Muhammed Fatih Erdem]  
**E-Posta:** [mm.fatiherdem@gmail.com]  
**Proje Linki:** [https://winnertenis.com](https://winnertenis.com)

---

<p align="center">Made with ❤️ for Tennis Lovers</p>

using KirikkaleTenisAkademi.Application.Interfaces;
using KirikkaleTenisAkademi.Domain.Entities;
using KirikkaleTenisAkademi.Infrastructure.Persistence;
using KirikkaleTenisAkademi.Infrastructure.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace KirikkaleTenisAkademi.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // 1. Veritabanı (MSSQL)
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

        // 2. Identity (Kullanıcı Yönetimi) Bağlantısı
        services.AddIdentity<AppUser, IdentityRole>(options => 
        {
            // Şifre kuralları (Zaten vardır)
            options.Password.RequireDigit = false;
            options.Password.RequiredLength = 6;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireLowercase = false;
                // 🔥 YENİ EKLENEN KISIMLAR:
            options.User.RequireUniqueEmail = true;       // Aynı maille tekrar kayıt olunamasın
            options.SignIn.RequireConfirmedEmail = true;  // 🛑 MAİL ONAYI OLMADAN GİRİŞ YAPILAMAZ!
            // Kullanıcı adı olarak e-posta kullanılır; karakter kısıtı uygulanmaz.
            options.User.AllowedUserNameCharacters = string.Empty;
        })
        .AddEntityFrameworkStores<AppDbContext>()
        .AddDefaultTokenProviders(); // 👈 BU ÇOK ÖNEMLİ! Token üretmek için bunu mutlaka ekle.
        
        // Doğrulama ve şifre sıfırlama bağlantıları bu anahtarlarla imzalanır. Anahtarlar veritabanında
        // tutulmazsa uygulama her yeniden başladığında (IIS geri dönüşümü) gönderilmiş bağlantılar geçersiz olur.
        services.AddDataProtection()
            .SetApplicationName("WinnerTenis")
            .PersistKeysToDbContext<AppDbContext>();

        // Doğrulama / şifre sıfırlama bağlantıları 3 gün geçerlidir.
        services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromDays(3));

        // 3. Auth Servisini Kaydet
        services.AddScoped<IAuthService, AuthService>();


        services.AddScoped<IEmailService, SmtpEmailService>();
        services.AddScoped<ICreditService, CreditService>();
        return services;
    }
}
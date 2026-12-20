using System.Text;
using KirikkaleTenisAkademi.API;
using KirikkaleTenisAkademi.Domain.Entities;
using KirikkaleTenisAkademi.Infrastructure;
using KirikkaleTenisAkademi.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// ==========================================
// 1. SERVİSLER
// ==========================================

// CORS: yalnızca web uygulamasının adresi. Geliştirmede ek adresler "Cors:AllowedOrigins" ile verilebilir.
var allowedOrigins = new List<string> { AppConstants.WebBaseUrl };
// Site hem www'li hem www'siz adresten açılabildiği için ikisine de izin verilir.
allowedOrigins.Add(AppConstants.WebBaseUrl.Replace("://www.", "://"));
allowedOrigins.AddRange(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>());

builder.Services.AddCors(options =>
{
    options.AddPolicy("WebClient", policy => policy
        .WithOrigins(allowedOrigins.Distinct().ToArray())
        .AllowAnyMethod()
        .AllowAnyHeader());
});

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(option =>
{
    option.SwaggerDoc("v1", new OpenApiInfo { Title = "Winner Tenis API", Version = "v1" });

    option.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Description = "Lütfen token'ı 'Bearer {token}' formatında giriniz.",
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey
    });

    option.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddInfrastructure(builder.Configuration);

// JWT: gizli anahtar yapılandırmadan gelmek zorundadır; kodda varsayılan anahtar tutulmaz.
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var jwtSecret = jwtSettings["Secret"];
if (string.IsNullOrWhiteSpace(jwtSecret) || Encoding.UTF8.GetByteCount(jwtSecret) < 32)
{
    throw new InvalidOperationException(
        "JwtSettings:Secret tanımlı değil ya da 32 bayttan kısa. appsettings.json, kullanıcı gizli anahtarları ya da ortam değişkeni (JwtSettings__Secret) ile tanımlayın.");
}

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
    };
});

builder.Services.AddAuthorization();

var app = builder.Build();

// ==========================================
// 2. VERİTABANI GÜNCELLEME
// ==========================================
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Veritabanı güncellenirken hata oluştu (migration).");
    }
}

// ==========================================
// 3. MIDDLEWARE
// ==========================================

// Swagger yalnızca geliştirme ortamında açıktır.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseStaticFiles();
app.UseHttpsRedirection();

app.UseCors("WebClient"); // Authentication'dan önce olmalı
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// ==========================================
// 4. BAŞLANGIÇ VERİSİ (roller ve ilk yönetici)
// ==========================================
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        foreach (var role in new[] { "Admin", "Coach", "Student" })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        // İlk yönetici yalnızca sistemde hiç yönetici yoksa ve şifresi yapılandırmada verilmişse oluşturulur.
        // (Seed:AdminEmail / Seed:AdminPassword — ortam değişkeni: Seed__AdminPassword)
        var admins = await userManager.GetUsersInRoleAsync("Admin");
        if (admins.Count == 0)
        {
            var adminEmail = app.Configuration["Seed:AdminEmail"] ?? "admin@tenis.com";
            var adminPassword = app.Configuration["Seed:AdminPassword"];

            if (string.IsNullOrWhiteSpace(adminPassword))
            {
                logger.LogWarning("Sistemde yönetici yok ve Seed:AdminPassword tanımlı değil; yönetici hesabı oluşturulmadı.");
            }
            else
            {
                var newAdmin = new AppUser
                {
                    UserName = "admin",
                    Email = adminEmail,
                    FirstName = "Sistem",
                    LastName = "Yöneticisi",
                    EmailConfirmed = true
                };

                var createResult = await userManager.CreateAsync(newAdmin, adminPassword);
                if (createResult.Succeeded)
                {
                    await userManager.AddToRoleAsync(newAdmin, "Admin");
                    logger.LogInformation("İlk yönetici hesabı oluşturuldu: {Email}", adminEmail);
                }
                else
                {
                    logger.LogError("Yönetici hesabı oluşturulamadı: {Errors}",
                        string.Join(", ", createResult.Errors.Select(e => e.Description)));
                }
            }
        }
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Başlangıç verisi oluşturulurken hata.");
    }
}

app.Run();

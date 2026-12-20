using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using KirikkaleTenisAkademi.Application.Interfaces; // E-posta servisi için
using KirikkaleTenisAkademi.Domain.Entities;
using KirikkaleTenisAkademi.Infrastructure.Persistence;
using KirikkaleTenisAkademi.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Net;
using KirikkaleTenisAkademi.Application.DTOs;
using Microsoft.AspNetCore.Identity.Data;
using LoginRequest = KirikkaleTenisAkademi.Application.DTOs.Auth.LoginRequest; // URL Encode için

namespace KirikkaleTenisAkademi.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly IConfiguration _configuration;
        private readonly AppDbContext _context; // Veritabanına direkt erişim
        private readonly IEmailService _emailService; // 📧 Mail Servisi

        public AuthController(UserManager<AppUser> userManager, 
                              IConfiguration configuration, 
                              AppDbContext context,
                              IEmailService emailService)
        {
            _userManager = userManager;
            _configuration = configuration;
            _context = context;
            _emailService = emailService;
        }

        // --- REGISTER (KAYIT OL VE MAİL AT) ---
        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterRequest request)
        {
            const string sentMessage = "Kayıt başarılı! Lütfen e-posta adresinize gelen bağlantıya tıklayarak hesabınızı doğrulayın.";
            const string notSentMessage = "Kaydınız oluşturuldu ancak doğrulama e-postası şu an gönderilemedi. Giriş ekranındaki \"Doğrulama e-postasını yeniden gönder\" seçeneğini kullanabilirsiniz.";

            // Telefon klavyeleri e-postanın sonuna boşluk ekleyebiliyor; baştaki/sondaki boşluklar atılır.
            var email = (request.Email ?? "").Trim();
            var firstName = (request.FirstName ?? "").Trim();
            var lastName = (request.LastName ?? "").Trim();
            var tckn = (request.TCKN ?? "").Trim();
            var phone = (request.PhoneNumber ?? "").Trim();

            if (firstName.Length == 0 || lastName.Length == 0) return BadRequest("Ad ve soyad zorunludur.");
            if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email) || email.Contains(' '))
                return BadRequest("Geçerli bir e-posta adresi giriniz.");
            if (string.IsNullOrEmpty(request.Password) || request.Password.Length < 6)
                return BadRequest("Şifre en az 6 karakter olmalıdır.");
            if (tckn.Length != 11 || !tckn.All(char.IsDigit)) return BadRequest("T.C. kimlik numarası 11 haneli olmalıdır.");
            if (phone.Length == 0) return BadRequest("Telefon numarası zorunludur.");
            if (request.BirthDate == default || request.BirthDate > DateTime.UtcNow)
                return BadRequest("Geçerli bir doğum tarihi giriniz.");

            var existing = await _userManager.FindByEmailAsync(email);
            if (existing != null)
            {
                if (existing.EmailConfirmed)
                    return BadRequest("Bu e-posta adresiyle zaten bir hesap var. Giriş yapabilir ya da şifrenizi sıfırlayabilirsiniz.");

                // Daha önce kayıt başlatılmış ama e-posta doğrulanmamış: kişi takılı kalmasın,
                // bilgileri güncelleyip doğrulama bağlantısını yeniden gönderiyoruz.
                existing.FirstName = firstName;
                existing.LastName = lastName;
                existing.TCKN = tckn;
                existing.PhoneNumber = phone;
                existing.BirthDate = request.BirthDate;
                existing.PasswordHash = _userManager.PasswordHasher.HashPassword(existing, request.Password);
                existing.SecurityStamp = Guid.NewGuid().ToString();
                var update = await _userManager.UpdateAsync(existing);
                if (!update.Succeeded) return BadRequest(DescribeErrors(update));

                return Ok(new { message = await TrySendConfirmationEmailAsync(existing) ? sentMessage : notSentMessage });
            }

            var user = new AppUser
            {
                // Kullanıcı adı ayrıca sorulmaz; e-posta adresi kullanılır (her zaman benzersizdir).
                UserName = email,
                Email = email,
                FirstName = firstName,
                LastName = lastName,
                TCKN = tckn,
                PhoneNumber = phone,
                BirthDate = request.BirthDate,
                LessonCredits = 0,
                GroupCredits = 0,
                EmailConfirmed = false,
                Level = Domain.Enums.TennisLevel.Beginner,
                RegistrationDate = DateTime.UtcNow
            };

            var created = await _userManager.CreateAsync(user, request.Password);
            if (!created.Succeeded) return BadRequest(DescribeErrors(created));

            var roleResult = await _userManager.AddToRoleAsync(user, "Student");
            if (!roleResult.Succeeded)
            {
                // Rolsüz hesap bırakmayalım.
                await _userManager.DeleteAsync(user);
                return StatusCode(500, "Kayıt tamamlanamadı. Lütfen daha sonra tekrar deneyin.");
            }

            return Ok(new { message = await TrySendConfirmationEmailAsync(user) ? sentMessage : notSentMessage });
        }

        private static string DescribeErrors(IdentityResult result)
        {
            var messages = result.Errors.Select(e => e.Code switch
            {
                "DuplicateEmail" or "DuplicateUserName" => "Bu e-posta adresiyle zaten bir hesap var.",
                "InvalidEmail" => "Geçerli bir e-posta adresi giriniz.",
                "PasswordTooShort" => "Şifre en az 6 karakter olmalıdır.",
                _ => e.Description
            }).Distinct();
            return string.Join(" ", messages);
        }

        // Bağlantılardaki token URL'de bozulmasın diye Base64Url olarak taşınır.
        private static string EncodeToken(string token) =>
            Microsoft.AspNetCore.WebUtilities.WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

        private static string DecodeToken(string token)
        {
            try
            {
                var decoded = Encoding.UTF8.GetString(Microsoft.AspNetCore.WebUtilities.WebEncoders.Base64UrlDecode(token));
                // Geçerli bir Identity token'ı yazdırılabilir Base64 metnidir; değilse eski biçimli bağlantıdır.
                if (decoded.Length > 0 && decoded.All(c => c < 128 && !char.IsControl(c))) return decoded;
            }
            catch (FormatException) { }
            return token.Replace(" ", "+");
        }

        // --- DOĞRULAMA E-POSTASINI YENİDEN GÖNDER ---
        [HttpPost("resend-confirmation")]
        public async Task<IActionResult> ResendConfirmation([FromBody] ForgotPasswordRequest model)
        {
            const string genericMessage = "Bu e-posta adresi kayıtlıysa ve henüz doğrulanmadıysa yeni bir doğrulama bağlantısı gönderildi.";
            if (string.IsNullOrWhiteSpace(model.Email)) return BadRequest("Lütfen e-posta adresinizi giriniz.");

            var user = await _userManager.FindByEmailAsync(model.Email.Trim());
            if (user != null && !user.EmailConfirmed)
            {
                if (!await TrySendConfirmationEmailAsync(user))
                    return StatusCode(503, "E-posta şu an gönderilemiyor. Lütfen daha sonra tekrar deneyin.");
            }
            return Ok(new { message = genericMessage });
        }

        private async Task<bool> TrySendConfirmationEmailAsync(AppUser user)
        {
            try
            {
                var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                var encodedToken = EncodeToken(token);
                var confirmationLink = $"{AppConstants.WebBaseUrl}/confirm-email-page?userId={user.Id}&token={encodedToken}";

                var subject = "Winner Tenis - Hesap Onayı";
                var body = $@"
                    <h3>Aramıza hoş geldin {WebUtility.HtmlEncode(user.FirstName)}!</h3>
                    <p>Hesabını aktifleştirmek için lütfen aşağıdaki butona tıkla:</p>
                    <a href='{confirmationLink}' style='background-color:#14532D; color:white; padding:10px 20px; text-decoration:none; border-radius:8px;'>Hesabımı Doğrula</a>
                    <p>Buton çalışmıyorsa bu adresi tarayıcına yapıştır: {confirmationLink}</p>
                    <p>Bağlantı 3 gün geçerlidir.</p>";

                await _emailService.SendEmailAsync(user.Email!, subject, body);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // --- EMAIL CONFIRM (MAİL ONAYLA) ---
        [HttpPost("confirm-email")]
        public async Task<IActionResult> ConfirmEmail([FromBody] ConfirmEmailDto model)
        {
            if (string.IsNullOrEmpty(model.UserId) || string.IsNullOrEmpty(model.Token))
                return BadRequest("Geçersiz istek.");

            var user = await _userManager.FindByIdAsync(model.UserId);
            if (user == null) return BadRequest("Kullanıcı bulunamadı.");

            // Bağlantıya ikinci kez tıklanırsa hata göstermeyelim.
            if (user.EmailConfirmed)
                return Ok(new { message = "E-posta adresiniz zaten doğrulanmış. Giriş yapabilirsiniz." });

            var result = await _userManager.ConfirmEmailAsync(user, DecodeToken(model.Token));
            if (result.Succeeded)
                return Ok(new { message = "E-posta başarıyla doğrulandı! Artık giriş yapabilirsiniz." });

            return BadRequest("Doğrulama başarısız. Bağlantının süresi dolmuş olabilir; giriş ekranından yeni doğrulama e-postası isteyebilirsiniz.");
        }

        // --- LOGIN (GİRİŞ YAP) ---
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginRequest request)
        {
            // Kullanıcıyı bul
            var user = await _userManager.FindByEmailAsync((request.Email ?? "").Trim());
            if (user == null) return Unauthorized(new { message = "E-posta ya da şifre hatalı." });

            // Önce şifre: hesabın doğrulanıp doğrulanmadığı yalnızca doğru şifreyi bilene söylenir.
            if (!await _userManager.CheckPasswordAsync(user, request.Password))
                return Unauthorized(new { message = "E-posta ya da şifre hatalı." });

            if (!await _userManager.IsEmailConfirmedAsync(user))
                return Unauthorized(new { code = "EmailNotConfirmed", message = "Giriş yapmadan önce e-posta adresinizi doğrulamanız gerekiyor." });

            // Rolleri al
            var userRoles = await _userManager.GetRolesAsync(user);

            // Token oluştur
            var authClaims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.UserName ?? ""),
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            foreach (var role in userRoles)
            {
                authClaims.Add(new Claim(ClaimTypes.Role, role));
            }

            var jwtSettings = _configuration.GetSection("JwtSettings");
            var secretKey = Encoding.UTF8.GetBytes(jwtSettings["Secret"]!);

            var token = new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],
                audience: jwtSettings["Audience"],
                expires: DateTime.Now.AddHours(3),
                claims: authClaims,
                signingCredentials: new SigningCredentials(new SymmetricSecurityKey(secretKey), SecurityAlgorithms.HmacSha256)
            );

            return Ok(new
            {
                token = new JwtSecurityTokenHandler().WriteToken(token),
                expiration = token.ValidTo,
                role = userRoles.FirstOrDefault()
            });
        }
        
        // --- PROFILE (PROFİL BİLGİSİ) ---
        [HttpGet("profile")]
        [Authorize]
        public async Task<IActionResult> GetProfile()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound("Kullanıcı bulunamadı.");

            var profile = new UserProfileDto
            {
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                UserName = user.UserName,
                PhoneNumber = user.PhoneNumber,
                TCKN = user.TCKN,
                BirthDate = user.BirthDate,
                Height = user.Height,
                Weight = user.Weight,
                Level = user.Level.ToString(),
                DominantHand = user.DominantHand.ToString(),
                BackhandStyle = user.BackhandStyle.ToString(),
                EmergencyContactName = user.EmergencyContactName,
                EmergencyContactPhone = user.EmergencyContactPhone,
                LessonCredits = user.LessonCredits,
                GroupCredits = user.GroupCredits
            };

            return Ok(profile);
        }

        [HttpPut("profile")]
        [Authorize]
        public async Task<IActionResult> UpdateProfile([FromBody] UserProfileDto model)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound("Kullanıcı bulunamadı.");

            user.FirstName = model.FirstName ?? user.FirstName;
            user.LastName = model.LastName ?? user.LastName;
            user.PhoneNumber = model.PhoneNumber ?? user.PhoneNumber;
            user.BirthDate = model.BirthDate; 
            user.Height = model.Height;
            user.Weight = model.Weight;
            user.EmergencyContactName = model.EmergencyContactName;
            user.EmergencyContactPhone = model.EmergencyContactPhone;

            if (!string.IsNullOrEmpty(model.Level) && Enum.TryParse<Domain.Enums.TennisLevel>(model.Level, out var level)) 
                user.Level = level;
        
            if (!string.IsNullOrEmpty(model.DominantHand) && Enum.TryParse<Domain.Enums.DominantHand>(model.DominantHand, out var hand)) 
                user.DominantHand = hand;
        
            if (!string.IsNullOrEmpty(model.BackhandStyle) && Enum.TryParse<Domain.Enums.BackhandStyle>(model.BackhandStyle, out var back)) 
                user.BackhandStyle = back;

            user.ConcurrencyStamp = Guid.NewGuid().ToString();

            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                return Ok(new { message = "Profil güncellendi." });
            }

            return BadRequest(result.Errors);
        }
        
        // ==========================================
        // 🔥 ŞİFREMİ UNUTTUM (Link Gönder)
        // ==========================================
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest model)
        {
            if (string.IsNullOrEmpty(model.Email))
                return BadRequest("Lütfen e-posta adresinizi giriniz.");

            var user = await _userManager.FindByEmailAsync(model.Email.Trim());
            // Hesabın var olup olmadığı dışarıya sızdırılmaz: her durumda aynı yanıt döner.
            const string genericMessage = "Bu e-posta adresi kayıtlıysa şifre sıfırlama bağlantısı gönderildi.";
            if (user == null)
                return Ok(new { message = genericMessage });

            // Token oluştur
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var encodedToken = EncodeToken(token);

            // Frontend'deki Şifre Sıfırlama Sayfasının Linki
            var frontendUrl = AppConstants.WebBaseUrl; 
            var resetLink = $"{frontendUrl}/reset-password?email={WebUtility.UrlEncode(user.Email)}&token={encodedToken}";

            var subject = "Winner Tenis - Şifre Sıfırlama";
            var body = $@"
                <h3>Şifreni mi unuttun?</h3>
                <p>Sorun değil, aşağıdaki linke tıklayarak yeni şifreni belirleyebilirsin:</p>
                <a href='{resetLink}' style='background-color:#14532D; color:white; padding:10px 20px; text-decoration:none; border-radius:8px;'>Şifremi Sıfırla</a>
                <p>Bu işlemi sen yapmadıysan, bu maili görmezden gelebilirsin.</p>";

            try
            {
                await _emailService.SendEmailAsync(user.Email!, subject, body);
            }
            catch (Exception)
            {
                return StatusCode(503, "E-posta şu an gönderilemiyor. Lütfen daha sonra tekrar deneyin.");
            }

            return Ok(new { message = genericMessage });
        }

        // ==========================================
        // 🔥 ŞİFREYİ SIFIRLA (Yeni Şifreyi Kaydet)
        // ==========================================
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest model)
        {
            if (string.IsNullOrEmpty(model.Email) || string.IsNullOrEmpty(model.Token) || string.IsNullOrEmpty(model.NewPassword))
                return BadRequest("Eksik bilgi.");

            var user = await _userManager.FindByEmailAsync(model.Email.Trim());
            if (user == null) return BadRequest("Şifre sıfırlanamadı. Bağlantının süresi dolmuş olabilir.");

            var result = await _userManager.ResetPasswordAsync(user, DecodeToken(model.Token), model.NewPassword);

            if (result.Succeeded)
            {
                // Güvenlik damgasını güncelle (eski oturumları düşürmek için iyi bir pratiktir)
                await _userManager.UpdateSecurityStampAsync(user);
                // Bağlantı kişinin e-postasına gittiği için, şifresini sıfırlayan kişi adresin sahibidir.
                if (!user.EmailConfirmed)
                {
                    user.EmailConfirmed = true;
                    await _userManager.UpdateAsync(user);
                }
                return Ok(new { message = "Şifreniz başarıyla güncellendi! Giriş yapabilirsiniz." });
            }

            // Hataları döndür (Örn: Token süresi dolmuş, şifre çok basit vs.)
            if (result.Errors.Any(e => e.Code == "InvalidToken"))
                return BadRequest("Bağlantının süresi dolmuş ya da bağlantı daha önce kullanılmış. Lütfen yeniden şifre sıfırlama isteyin.");
            return BadRequest(DescribeErrors(result));
        }
    }

    // Register Modeli
    public class RegisterRequest
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string TCKN { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public DateTime BirthDate { get; set; }
    }
    
    // Şifremi Unuttum İsteği
    public class ForgotPasswordRequest
    {
        public string Email { get; set; } = string.Empty;
    }

    // Şifre Sıfırlama İsteği
    public class ResetPasswordRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Token { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }
}
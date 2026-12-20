using KirikkaleTenisAkademi.Application.Interfaces;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;

namespace KirikkaleTenisAkademi.Infrastructure.Services
{
    /// <summary>
    /// SMTP ile e-posta gönderir. Bağlantı güvenliği porta göre seçilir:
    /// 465 → doğrudan SSL, diğerleri → sunucu destekliyorsa STARTTLS.
    /// </summary>
    public class SmtpEmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<SmtpEmailService> _logger;

        public SmtpEmailService(IConfiguration configuration, ILogger<SmtpEmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendEmailAsync(string toEmail, string subject, string body)
        {
            var settings = _configuration.GetSection("EmailSettings");
            var senderEmail = settings["SenderEmail"];
            var smtpServer = settings["SmtpServer"];
            if (string.IsNullOrWhiteSpace(senderEmail) || string.IsNullOrWhiteSpace(smtpServer))
                throw new InvalidOperationException("EmailSettings:SenderEmail ve EmailSettings:SmtpServer tanımlı olmalıdır.");

            var port = int.TryParse(settings["Port"], out var p) ? p : 587;
            var userName = string.IsNullOrWhiteSpace(settings["UserName"]) ? senderEmail : settings["UserName"]!;
            var password = settings["Password"];

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(settings["SenderName"] ?? "Winner Tenis", senderEmail));
            message.To.Add(MailboxAddress.Parse(toEmail));
            message.Subject = subject;
            message.Body = new BodyBuilder { HtmlBody = body }.ToMessageBody();

            var security = port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTlsWhenAvailable;

            try
            {
                using var client = new SmtpClient { Timeout = 20000 };
                await client.ConnectAsync(smtpServer, port, security);
                if (!string.IsNullOrEmpty(password) && client.Capabilities.HasFlag(MailKit.Net.Smtp.SmtpCapabilities.Authentication))
                    await client.AuthenticateAsync(userName, password);
                await client.SendAsync(message);
                await client.DisconnectAsync(true);
            }
            catch (Exception ex)
            {
                // Neden gönderilemediği sunucu günlüğünde görünsün; çağıran taraf kullanıcıya uygun mesajı verir.
                _logger.LogError(ex, "E-posta gönderilemedi. Sunucu: {Server}:{Port}, alıcı: {To}", smtpServer, port, toEmail);
                throw;
            }
        }
    }
}

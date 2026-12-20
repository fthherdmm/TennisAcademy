using System.Security.Claims;
using KirikkaleTenisAkademi.Application.DTOs.Credits;
using KirikkaleTenisAkademi.Application.Interfaces;
using KirikkaleTenisAkademi.Domain.Entities;
using KirikkaleTenisAkademi.Domain.Enums;
using KirikkaleTenisAkademi.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KirikkaleTenisAkademi.API.Controllers
{
    /// <summary>
    /// Paketler akademide elden satılır; kredi, satışı yapan koç ya da yönetici tarafından buradan yüklenir.
    /// Her bakiye değişikliği kredi hareketleri tablosuna yazılır.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class CreditsController : ControllerBase
    {
        private const int MaxMakeupAmount = 5;

        private readonly AppDbContext _context;
        private readonly ICreditService _credits;

        public CreditsController(AppDbContext context, ICreditService credits)
        {
            _context = context;
            _credits = credits;
        }

        // Kredi yüklenebilecek öğrenciler
        [HttpGet("students")]
        [Authorize(Roles = "Coach,Admin")]
        public async Task<ActionResult<List<StudentCreditSummaryDto>>> GetStudents()
        {
            var students = await StudentsQuery()
                .OrderBy(u => u.FirstName).ThenBy(u => u.LastName)
                .Select(u => new StudentCreditSummaryDto
                {
                    StudentId = u.Id,
                    FullName = u.FirstName + " " + u.LastName,
                    Email = u.Email ?? "",
                    Phone = u.PhoneNumber,
                    LessonCredits = u.LessonCredits,
                    GroupCredits = u.GroupCredits
                })
                .ToListAsync();

            return Ok(students);
        }

        // Satılan paketi öğrenciye yükle
        [HttpPost("load-packet")]
        [Authorize(Roles = "Coach,Admin")]
        public async Task<IActionResult> LoadPacket([FromBody] LoadPacketRequest request)
        {
            var student = await FindStudentAsync(request.StudentId);
            if (student == null) return NotFound("Öğrenci bulunamadı.");

            var packet = await _context.LessonPackets.FindAsync(request.PacketId);
            if (packet == null) return NotFound("Paket bulunamadı.");
            if (!packet.IsActive) return BadRequest("Bu paket şu an satışta değil.");
            if (packet.CreditAmount <= 0) return BadRequest("Paketin kredi miktarı geçersiz.");

            var (actorId, actorName) = await GetActorAsync();
            var tx = _credits.Apply(student, packet.Type, packet.CreditAmount, CreditTransactionType.PacketLoad,
                actorId, actorName, request.Note, packet);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = $"{packet.Name} yüklendi: +{packet.CreditAmount} {CreditLabel(packet.Type)} kredisi.",
                transactionId = tx.Id,
                lessonCredits = student.LessonCredits,
                groupCredits = student.GroupCredits
            });
        }

        // Telafi kredisi (koç en fazla MaxMakeupAmount kredi verebilir)
        [HttpPost("makeup")]
        [Authorize(Roles = "Coach,Admin")]
        public async Task<IActionResult> Makeup([FromBody] MakeupCreditRequest request)
        {
            if (request.Amount < 1 || request.Amount > MaxMakeupAmount)
                return BadRequest($"Telafi kredisi 1 ile {MaxMakeupAmount} arasında olmalıdır.");
            if (!TryParseCreditType(request.CreditType, out var creditType))
                return BadRequest("Geçersiz kredi türü.");
            if (string.IsNullOrWhiteSpace(request.Note))
                return BadRequest("Telafi kredisi için kısa bir açıklama yazın.");

            var student = await FindStudentAsync(request.StudentId);
            if (student == null) return NotFound("Öğrenci bulunamadı.");

            var (actorId, actorName) = await GetActorAsync();
            _credits.Apply(student, creditType, request.Amount, CreditTransactionType.Makeup, actorId, actorName, request.Note);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = $"+{request.Amount} {CreditLabel(creditType)} telafi kredisi yüklendi.",
                lessonCredits = student.LessonCredits,
                groupCredits = student.GroupCredits
            });
        }

        // Yönetici düzeltmesi (artı ya da eksi)
        [HttpPost("adjust")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Adjust([FromBody] AdjustCreditRequest request)
        {
            if (request.Amount == 0) return BadRequest("Miktar sıfır olamaz.");
            if (Math.Abs(request.Amount) > 500) return BadRequest("Tek seferde en fazla 500 kredi düzeltilebilir.");
            if (!TryParseCreditType(request.CreditType, out var creditType))
                return BadRequest("Geçersiz kredi türü.");
            if (string.IsNullOrWhiteSpace(request.Note))
                return BadRequest("Düzeltme için bir açıklama yazın.");

            var student = await FindStudentAsync(request.StudentId);
            if (student == null) return NotFound("Öğrenci bulunamadı.");

            var (actorId, actorName) = await GetActorAsync();
            try
            {
                _credits.Apply(student, creditType, request.Amount, CreditTransactionType.Adjustment, actorId, actorName, request.Note);
            }
            catch (CreditException ex)
            {
                return BadRequest(ex.Message);
            }
            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Bakiye düzeltildi.",
                lessonCredits = student.LessonCredits,
                groupCredits = student.GroupCredits
            });
        }

        // Bir öğrencinin kredi geçmişi
        [HttpGet("student/{studentId}")]
        [Authorize(Roles = "Coach,Admin")]
        public async Task<ActionResult<List<CreditTransactionDto>>> GetStudentHistory(string studentId, [FromQuery] int take = 100)
        {
            return Ok(await ProjectAsync(_context.CreditTransactions.Where(t => t.StudentId == studentId), take));
        }

        // Giriş yapan öğrencinin kendi geçmişi
        [HttpGet("my")]
        public async Task<ActionResult<List<CreditTransactionDto>>> GetMyHistory([FromQuery] int take = 100)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return Ok(await ProjectAsync(_context.CreditTransactions.Where(t => t.StudentId == userId), take));
        }

        // Koçun kendi yaptığı yüklemeler
        [HttpGet("performed-by-me")]
        [Authorize(Roles = "Coach,Admin")]
        public async Task<ActionResult<List<CreditTransactionDto>>> GetPerformedByMe([FromQuery] int take = 100)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var query = _context.CreditTransactions.Where(t => t.PerformedByUserId == userId
                && (t.Type == CreditTransactionType.PacketLoad || t.Type == CreditTransactionType.Makeup || t.Type == CreditTransactionType.Adjustment));
            return Ok(await ProjectAsync(query, take));
        }

        // Tüm yüklemeler ve düzeltmeler (yönetici)
        [HttpGet("recent")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<List<CreditTransactionDto>>> GetRecent([FromQuery] int take = 200, [FromQuery] bool includeUsage = false)
        {
            var query = _context.CreditTransactions.AsQueryable();
            if (!includeUsage)
                query = query.Where(t => t.Type == CreditTransactionType.PacketLoad
                    || t.Type == CreditTransactionType.Makeup
                    || t.Type == CreditTransactionType.Adjustment);
            return Ok(await ProjectAsync(query, take));
        }

        // ---------------------------------------------------------------

        private IQueryable<AppUser> StudentsQuery() =>
            from user in _context.Users
            join userRole in _context.UserRoles on user.Id equals userRole.UserId
            join role in _context.Roles on userRole.RoleId equals role.Id
            where role.Name == "Student"
            select user;

        private Task<AppUser?> FindStudentAsync(string studentId) =>
            StudentsQuery().FirstOrDefaultAsync(u => u.Id == studentId);

        private async Task<(string Id, string Name)> GetActorAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            var actor = await _context.Users.AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new { u.FirstName, u.LastName })
                .FirstOrDefaultAsync();
            var name = actor == null ? "Bilinmiyor" : $"{actor.FirstName} {actor.LastName}".Trim();
            if (User.IsInRole("Admin")) name += " (Yönetici)";
            return (userId, name);
        }

        private static async Task<List<CreditTransactionDto>> ProjectAsync(IQueryable<CreditTransaction> query, int take)
        {
            take = Math.Clamp(take, 1, 500);
            var rows = await query
                .OrderByDescending(t => t.CreatedDate).ThenByDescending(t => t.Id)
                .Take(take)
                .Select(t => new
                {
                    t.Id, t.CreatedDate, t.StudentId,
                    StudentName = t.Student!.FirstName + " " + t.Student.LastName,
                    t.CreditType, t.Type, t.Amount, t.BalanceAfter,
                    t.PerformedByName, t.PacketName, t.PacketPrice, t.Note
                })
                .ToListAsync();

            return rows.Select(t => new CreditTransactionDto
            {
                Id = t.Id,
                Date = t.CreatedDate,
                StudentId = t.StudentId,
                StudentName = t.StudentName,
                CreditType = t.CreditType.ToString(),
                Type = t.Type.ToString(),
                Amount = t.Amount,
                BalanceAfter = t.BalanceAfter,
                PerformedByName = t.PerformedByName,
                PacketName = t.PacketName,
                PacketPrice = t.PacketPrice,
                Note = t.Note
            }).ToList();
        }

        private static bool TryParseCreditType(string? value, out LessonType type) =>
            Enum.TryParse(value, ignoreCase: true, out type) && Enum.IsDefined(type);

        private static string CreditLabel(LessonType type) => type == LessonType.Group ? "grup dersi" : "özel ders";
    }
}

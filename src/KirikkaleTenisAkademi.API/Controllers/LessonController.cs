using System.Security.Claims;
using KirikkaleTenisAkademi.Application.Common;
using KirikkaleTenisAkademi.Application.DTOs;
using KirikkaleTenisAkademi.Application.Interfaces;
using KirikkaleTenisAkademi.Domain.Entities;
using KirikkaleTenisAkademi.Domain.Enums;
using KirikkaleTenisAkademi.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KirikkaleTenisAkademi.API.Controllers
{
    /// <summary>Öğrencinin kendi rezervasyon işlemleri.</summary>
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class LessonController : ControllerBase
    {
        /// <summary>Rezervasyon ve iptal, ders saatine en az bu kadar kala yapılabilir.</summary>
        public const int MinHoursBeforeLesson = 12;
        /// <summary>Koçun o günkü bir önceki dersinden sonra bırakılabilecek en uzun boşluk.</summary>
        public const int MaxGapHours = 2;
        public const int FirstLessonHour = 9;
        public const int LastLessonHour = 21;

        private readonly AppDbContext _context;
        private readonly ICreditService _credits;

        public LessonController(AppDbContext context, ICreditService credits)
        {
            _context = context;
            _credits = credits;
        }

        // ==========================================
        // DERS REZERVASYONU
        // ==========================================
        [HttpPost("book")]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> BookLesson([FromBody] BookLessonRequest request)
        {
            var isGroup = string.Equals(request.LessonType, "Group", StringComparison.OrdinalIgnoreCase);

            // Dersler tam saatte başlar ve 1 saat sürer.
            var startUtc = AcademyClock.NormalizeToUtc(request.StartTime);
            var endUtc = startUtc.AddHours(1);
            var startLocal = AcademyClock.ToLocal(startUtc);

            if (startLocal.Minute != 0 || startLocal.Second != 0)
                return BadRequest("Dersler tam saatte başlar.");
            if (startLocal.Hour < FirstLessonHour || startLocal.Hour > LastLessonHour)
                return BadRequest($"Dersler {FirstLessonHour:00}:00 - {LastLessonHour + 1:00}:00 arasında alınabilir.");
            if (startUtc < DateTime.UtcNow.AddHours(MinHoursBeforeLesson))
                return BadRequest($"Ders saatine {MinHoursBeforeLesson} saatten az kaldığı için rezervasyon yapılamaz. Lütfen daha ileri bir saat seçin.");

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var student = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (student == null) return Unauthorized("Kullanıcı bulunamadı.");

            if (!await _context.Coaches.AnyAsync(c => c.Id == request.CoachId))
                return NotFound("Eğitmen bulunamadı.");

            // Koç müsait mi?
            var isBlocked = await _context.CoachUnavailabilities
                .AnyAsync(u => u.CoachId == request.CoachId && u.StartTime < endUtc && u.EndTime > startUtc);
            var hasPrivateLesson = await ActivePrivateBookings()
                .AnyAsync(b => b.CoachId == request.CoachId && b.StartTime < endUtc && b.EndTime > startUtc);
            var hasGroupLesson = await _context.GroupLessons
                .AnyAsync(g => g.CoachId == request.CoachId && g.IsActive && g.StartTime < endUtc && g.EndTime > startUtc);

            if (isBlocked || hasPrivateLesson || hasGroupLesson)
                return BadRequest("Eğitmen bu saatte müsait değil.");

            // Öğrencinin aynı saatte başka dersi var mı?
            var studentBusyPrivate = await ActivePrivateBookings()
                .AnyAsync(b => b.StudentId == userId && b.StartTime < endUtc && b.EndTime > startUtc);
            var studentBusyGroup = await _context.GroupLessonRegistrations
                .AnyAsync(r => r.StudentId == userId && r.GroupLesson.IsActive
                               && r.GroupLesson.StartTime < endUtc && r.GroupLesson.EndTime > startUtc);
            if (studentBusyPrivate || studentBusyGroup)
                return BadRequest("Bu saatte zaten başka bir dersiniz var.");

            // Ders bütünlüğü: koçun o günkü bir önceki dersinden sonra en fazla MaxGapHours boşluk kalabilir.
            var dayStartUtc = AcademyClock.ToUtc(startLocal.Date);
            var dayEndUtc = dayStartUtc.AddDays(1);

            var privateEndTimes = await ActivePrivateBookings()
                .Where(b => b.CoachId == request.CoachId && b.EndTime > dayStartUtc && b.StartTime < dayEndUtc)
                .Select(b => b.EndTime)
                .ToListAsync();
            var groupEndTimes = await _context.GroupLessons
                .Where(g => g.CoachId == request.CoachId && g.IsActive && g.EndTime > dayStartUtc && g.StartTime < dayEndUtc)
                .Select(g => g.EndTime)
                .ToListAsync();

            var previousEnd = privateEndTimes.Concat(groupEndTimes)
                .Where(t => t <= startUtc)
                .OrderByDescending(t => t)
                .FirstOrDefault();

            if (previousEnd != default && (startUtc - previousEnd).TotalHours > MaxGapHours)
            {
                var prevLocal = AcademyClock.ToLocal(previousEnd).ToString("HH:mm");
                return BadRequest($"Eğitmenin {prevLocal}'da biten dersinden sonra en fazla {MaxGapHours} saat boşluk bırakılabilir. Lütfen daha yakın bir saat seçin.");
            }

            var studentName = $"{student.FirstName} {student.LastName}".Trim();
            var slotText = startLocal.ToString("dd.MM.yyyy HH:mm");

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                if (isGroup)
                {
                    _credits.Apply(student, LessonType.Group, -1, CreditTransactionType.Booking,
                        student.Id, studentName, $"Grup dersi rezervasyonu: {slotText}");

                    // Öğrenci kendi grubu için saati ayırır.
                    var groupLesson = new GroupLesson
                    {
                        CoachId = request.CoachId,
                        Title = $"{studentName} (Grup)",
                        Description = "Öğrenci tarafından oluşturulan grup rezervasyonu.",
                        StartTime = startUtc,
                        EndTime = endUtc,
                        Capacity = 4,
                        CreditCost = 1,
                        MinLevel = TennisLevel.Beginner,
                        IsActive = true,
                        Registrations = new List<GroupLessonRegistration>
                        {
                            new GroupLessonRegistration { StudentId = student.Id, RegistrationDate = DateTime.UtcNow }
                        }
                    };
                    _context.GroupLessons.Add(groupLesson);
                }
                else
                {
                    _credits.Apply(student, LessonType.Private, -1, CreditTransactionType.Booking,
                        student.Id, studentName, $"Özel ders rezervasyonu: {slotText}");

                    _context.LessonBookings.Add(new LessonBooking
                    {
                        StudentId = student.Id,
                        CoachId = request.CoachId,
                        StartTime = startUtc,
                        EndTime = endUtc,
                        Status = BookingStatus.Confirmed,
                        CreatedDate = DateTime.UtcNow
                    });
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (CreditException ex)
            {
                await transaction.RollbackAsync();
                return BadRequest(ex.Message + " Paket almak için eğitmeninizle görüşün.");
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, "Rezervasyon kaydedilemedi. Lütfen tekrar deneyin.");
            }

            return Ok(new
            {
                message = isGroup ? "Grup dersi rezervasyonunuz onaylandı." : "Özel ders rezervasyonunuz onaylandı.",
                lessonCredits = student.LessonCredits,
                groupCredits = student.GroupCredits
            });
        }

        // ==========================================
        // DERSLERİM
        // ==========================================
        [HttpGet("my-bookings")]
        public async Task<IActionResult> GetMyBookings()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var privateLessons = await _context.LessonBookings
                .Where(b => b.StudentId == userId && b.Status != BookingStatus.Cancelled)
                .Select(b => new
                {
                    Id = b.Id,
                    CoachName = b.Coach.FirstName + " " + b.Coach.LastName,
                    StartTime = b.StartTime,
                    EndTime = b.EndTime,
                    Status = b.Status.ToString(),
                    LessonType = "Private"
                })
                .ToListAsync();

            var groupLessons = await _context.GroupLessonRegistrations
                .Where(r => r.StudentId == userId && r.GroupLesson.IsActive)
                .Select(r => new
                {
                    Id = r.GroupLessonId,
                    CoachName = r.GroupLesson.Coach.FirstName + " " + r.GroupLesson.Coach.LastName,
                    StartTime = r.GroupLesson.StartTime,
                    EndTime = r.GroupLesson.EndTime,
                    Status = "Confirmed",
                    LessonType = "Group"
                })
                .ToListAsync();

            return Ok(privateLessons.Concat(groupLessons).OrderByDescending(x => x.StartTime).ToList());
        }

        // ==========================================
        // ÖĞRENCİNİN KENDİ DERSİNİ İPTAL ETMESİ
        // type: "Private" | "Group". Verilmezse önce özel ders, sonra grup dersi aranır.
        // ==========================================
        [HttpPut("cancel-my-booking/{bookingId}")]
        public async Task<IActionResult> CancelMyBooking(int bookingId, [FromQuery] string? type = null)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var student = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (student == null) return Unauthorized("Kullanıcı bulunamadı.");
            var studentName = $"{student.FirstName} {student.LastName}".Trim();

            var wantPrivate = type == null || type.Equals("Private", StringComparison.OrdinalIgnoreCase);
            var wantGroup = type == null || type.Equals("Group", StringComparison.OrdinalIgnoreCase);

            if (wantPrivate)
            {
                var booking = await _context.LessonBookings
                    .FirstOrDefaultAsync(b => b.Id == bookingId && b.StudentId == userId);

                if (booking != null)
                {
                    if (booking.Status == BookingStatus.Cancelled) return BadRequest("Ders zaten iptal edilmiş.");
                    var error = CancellationError(booking.StartTime);
                    if (error != null) return BadRequest(error);

                    booking.Status = BookingStatus.Cancelled;
                    _credits.Apply(student, LessonType.Private, +1, CreditTransactionType.Refund, student.Id, studentName,
                        $"Özel ders iptali: {AcademyClock.ToLocal(booking.StartTime):dd.MM.yyyy HH:mm}");
                    await _context.SaveChangesAsync();
                    return Ok(new { message = "Özel ders iptal edildi, krediniz iade edildi." });
                }
            }

            if (wantGroup)
            {
                var registration = await _context.GroupLessonRegistrations
                    .Include(r => r.GroupLesson).ThenInclude(g => g.Registrations)
                    .FirstOrDefaultAsync(r => r.GroupLessonId == bookingId && r.StudentId == userId);

                if (registration != null)
                {
                    var lesson = registration.GroupLesson;
                    var error = CancellationError(lesson.StartTime);
                    if (error != null) return BadRequest(error);

                    _credits.Apply(student, LessonType.Group, lesson.CreditCost, CreditTransactionType.Refund, student.Id, studentName,
                        $"Grup dersi iptali: {AcademyClock.ToLocal(lesson.StartTime):dd.MM.yyyy HH:mm}");

                    // Gruptaki son kişi ayrılıyorsa saat de boşa çıkar.
                    if (lesson.Registrations.Count <= 1) _context.GroupLessons.Remove(lesson);
                    else _context.GroupLessonRegistrations.Remove(registration);

                    await _context.SaveChangesAsync();
                    return Ok(new { message = "Grup dersi iptal edildi, krediniz iade edildi." });
                }
            }

            return NotFound("Ders bulunamadı.");
        }

        private IQueryable<LessonBooking> ActivePrivateBookings() =>
            _context.LessonBookings.Where(b => b.Status != BookingStatus.Cancelled && b.Status != BookingStatus.Rejected);

        private static string? CancellationError(DateTime startUtc)
        {
            if (startUtc < DateTime.UtcNow) return "Geçmiş ders iptal edilemez.";
            if (startUtc < DateTime.UtcNow.AddHours(MinHoursBeforeLesson))
                return $"Dersin başlamasına {MinHoursBeforeLesson} saatten az kaldığı için iptal edilemez. Eğitmeninizle iletişime geçin.";
            return null;
        }
    }
}

using KirikkaleTenisAkademi.Domain.Entities;
using KirikkaleTenisAkademi.Domain.Enums;
using KirikkaleTenisAkademi.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using KirikkaleTenisAkademi.Application.Common;
using KirikkaleTenisAkademi.Application.DTOs;
using KirikkaleTenisAkademi.Application.Interfaces;
using KirikkaleTenisAkademi.Web.Models;
using Microsoft.AspNetCore.Identity;

namespace KirikkaleTenisAkademi.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Coach")] // 🔒 Sadece Koçlar Girebilir
    public class CoachController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly UserManager<AppUser> _userManager;
        private readonly ICreditService _credits;

        public CoachController(AppDbContext context, UserManager<AppUser> userManager, ICreditService credits)
        {
            _context = context;
            _userManager = userManager;
            _credits = credits;
        }

        private static string CoachName(Coach coach) => $"{coach.FirstName} {coach.LastName}".Trim();

        // ==========================================
        // 1. TAKVİMİM (Liste Görünümü)
        // ==========================================
        [HttpGet("my-schedule")]
        public async Task<IActionResult> GetMySchedule()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var coach = await _context.Coaches.FirstOrDefaultAsync(c => c.AppUserId == userId);
            if (coach == null) return NotFound("Koç profili bulunamadı.");

            // Hem Bireysel Hem Grup Derslerini Getirelim
            var privateBookings = await _context.LessonBookings
                .Include(b => b.Student)
                .Where(b => b.CoachId == coach.Id && b.Status != BookingStatus.Cancelled)
                .Select(b => new 
                {
                    BookingId = b.Id,
                    FullDate = b.StartTime,
                    DateStr = b.StartTime.ToString("dd.MM.yyyy"),
                    Hour = b.StartTime.Hour,
                    StudentName = b.Student != null ? $"{b.Student.FirstName} {b.Student.LastName}" : "İsimsiz",
                    Status = "Private"
                })
                .ToListAsync();

            var groupLessons = await _context.GroupLessons
                .Where(g => g.CoachId == coach.Id && g.IsActive)
                .Select(g => new 
                {
                    BookingId = g.Id,
                    FullDate = g.StartTime,
                    DateStr = g.StartTime.ToString("dd.MM.yyyy"),
                    Hour = g.StartTime.Hour,
                    StudentName = g.Title, // "Ahmet (Grup)" yazar
                    Status = "Group"
                })
                .ToListAsync();

            var all = privateBookings.Concat(groupLessons).OrderBy(x => x.FullDate).ToList();

            return Ok(all);
        }

        // ==========================================
        // 2. ÖĞRENCİNİN YAKLAŞAN DERSLERİ
        // ==========================================
        // CoachController.cs içine yapıştır (Mevcut olanı değiştir)

        [HttpGet("student-lessons/{studentId}")]
        public async Task<IActionResult> GetStudentLessons(string studentId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var coach = await _context.Coaches.FirstOrDefaultAsync(c => c.AppUserId == userId);
            if (coach == null) return Unauthorized("Koç bulunamadı.");

            // 1. ÖZEL DERSLER (Koçun bu öğrenciyle olan dersleri)
            var privateLessons = await _context.LessonBookings
                .Where(b => b.CoachId == coach.Id 
                            && b.StudentId == studentId
                            && b.Status != BookingStatus.Cancelled
                            && b.StartTime >= DateTime.UtcNow) 
                .Select(b => new 
                {
                    Id = b.Id,
                    StartTime = b.StartTime,
                    EndTime = b.EndTime,
                    Type = "Private", // Ayrım için
                    Title = "Özel Ders"
                })
                .ToListAsync();

            // 2. GRUP DERSLERİ (Öğrencinin kayıtlı olduğu ve BU KOÇUN verdiği dersler)
            var groupLessons = await _context.GroupLessonRegistrations
                .Include(r => r.GroupLesson)
                .Where(r => r.StudentId == studentId 
                            && r.GroupLesson.CoachId == coach.Id // Sadece bu koçun dersleri
                            && r.GroupLesson.StartTime >= DateTime.UtcNow)
                .Select(r => new 
                {
                    Id = r.GroupLessonId, // Grup dersi ID'si
                    StartTime = r.GroupLesson.StartTime,
                    EndTime = r.GroupLesson.EndTime,
                    Type = "Group",
                    Title = r.GroupLesson.Title ?? "Grup Dersi"
                })
                .ToListAsync();

            // 3. LİSTELERİ BİRLEŞTİR VE SIRALA
            var allLessons = privateLessons.Concat(groupLessons)
                                           .OrderBy(x => x.StartTime)
                                           .ToList();

            return Ok(allLessons);
        }
        
        // ==========================================
        // 3. DERS İPTAL ET (Sadece Bireysel)
        // ==========================================
        [HttpPost("cancel-lesson/{bookingId}")]
        public async Task<IActionResult> CancelLesson(int bookingId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var coach = await _context.Coaches.FirstOrDefaultAsync(c => c.AppUserId == userId);
            if (coach == null) return Unauthorized("Koç profili bulunamadı.");

            var booking = await _context.LessonBookings
                .Include(b => b.Student)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null) return NotFound("Ders bulunamadı.");
            if (booking.CoachId != coach.Id) return BadRequest("Size ait olmayan bir dersi iptal edemezsiniz.");
            if (booking.Status == BookingStatus.Cancelled) return BadRequest("Ders zaten iptal edilmiş.");

            booking.Status = BookingStatus.Cancelled;
            if (booking.Student != null)
            {
                _credits.Apply(booking.Student, LessonType.Private, +1, CreditTransactionType.Refund, userId, CoachName(coach),
                    $"Eğitmen iptali (özel ders): {AcademyClock.ToLocal(booking.StartTime):dd.MM.yyyy HH:mm}");
            }

            await _context.SaveChangesAsync();
            return Ok(new { message = "Ders iptal edildi ve kredi iade edildi." });
        }

        [HttpPost("cancel-group-lesson/{groupLessonId}")]
        public async Task<IActionResult> CancelGroupLesson(int groupLessonId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var coach = await _context.Coaches.FirstOrDefaultAsync(c => c.AppUserId == userId);
            if (coach == null) return Unauthorized();

            var groupLesson = await _context.GroupLessons
                .Include(g => g.Registrations).ThenInclude(r => r.Student)
                .FirstOrDefaultAsync(g => g.Id == groupLessonId);

            if (groupLesson == null) return NotFound("Grup dersi bulunamadı.");
            if (groupLesson.CoachId != coach.Id) return BadRequest("Size ait olmayan bir dersi iptal edemezsiniz.");

            // Derse kayıtlı herkese kredisi iade edilir.
            foreach (var registration in groupLesson.Registrations)
            {
                if (registration.Student == null) continue;
                _credits.Apply(registration.Student, LessonType.Group, groupLesson.CreditCost, CreditTransactionType.Refund, userId, CoachName(coach),
                    $"Eğitmen iptali (grup dersi): {AcademyClock.ToLocal(groupLesson.StartTime):dd.MM.yyyy HH:mm}");
            }

            _context.GroupLessons.Remove(groupLesson); // kayıtlar cascade ile silinir
            await _context.SaveChangesAsync();
            return Ok(new { message = "Grup dersi iptal edildi ve kredi iade edildi." });
        }

        // ==========================================
        // 4. ÖĞRENCİLERİM
        // ==========================================
        [HttpGet("my-students")]
        public async Task<IActionResult> GetMyStudents()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var coach = await _context.Coaches.FirstOrDefaultAsync(c => c.AppUserId == userId);
            if (coach == null) return NotFound("Koç profili bulunamadı.");

            var students = await _context.LessonBookings
                .Where(b => b.CoachId == coach.Id && b.Student != null)
                .Select(b => b.Student)
                .Distinct()
                .Select(s => new 
                {
                    s.Id,
                    FullName = $"{s.FirstName} {s.LastName}",
                    s.Email,
                    s.ProfileImageUrl
                })
                .ToListAsync();

            return Ok(students);
        }
        
        // ==========================================
        // 5. MÜSAİTLİK YÖNETİMİ (Zaman Kapatma)
        // ==========================================
        public class BlockTimeRequest
        {
            public DateTime StartTime { get; set; }
            public DateTime EndTime { get; set; }
            public string? Reason { get; set; }
        }

        [HttpPost("block-time")]
        public async Task<IActionResult> BlockTime([FromBody] BlockTimeRequest request)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var coach = await _context.Coaches.FirstOrDefaultAsync(c => c.AppUserId == userId);
            if (coach == null) return Unauthorized("Koç profili bulunamadı.");

            var startUtc = AcademyClock.NormalizeToUtc(request.StartTime);
            var endUtc = AcademyClock.NormalizeToUtc(request.EndTime);

            if (startUtc < DateTime.UtcNow) return BadRequest("Geçmiş bir tarihi kapatamazsınız.");
            if (endUtc <= startUtc) return BadRequest("Bitiş saati hatalı.");

            // Kontrol: O saatte Bireysel Ders var mı?
            var hasPrivate = await _context.LessonBookings.AnyAsync(b => b.CoachId == coach.Id && b.Status == BookingStatus.Confirmed && b.StartTime < endUtc && b.EndTime > startUtc);
            
            // Kontrol: O saatte Grup Dersi var mı?
            var hasGroup = await _context.GroupLessons.AnyAsync(g => g.CoachId == coach.Id && g.IsActive && g.StartTime < endUtc && g.EndTime > startUtc);

            if (hasPrivate || hasGroup) return BadRequest("Bu saat aralığında dersiniz var, kapatamazsınız.");

            var unavailable = new CoachUnavailability
            {
                CoachId = coach.Id,
                StartTime = startUtc,
                EndTime = endUtc,
                Reason = request.Reason
            };

            _context.CoachUnavailabilities.Add(unavailable);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Zaman aralığı kapatıldı." });
        }

        [HttpGet("my-unavailabilities")]
        public async Task<IActionResult> GetMyUnavailabilities()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var coach = await _context.Coaches.FirstOrDefaultAsync(c => c.AppUserId == userId);
            if (coach == null) return Unauthorized();

            var blocks = await _context.CoachUnavailabilities
                .Where(u => u.CoachId == coach.Id && u.EndTime > DateTime.UtcNow)
                .OrderBy(u => u.StartTime)
                .Select(u => new { u.Id, u.StartTime, u.EndTime, u.Reason })
                .ToListAsync();

            return Ok(blocks);
        }

        [HttpDelete("unblock-time/{id}")]
        public async Task<IActionResult> UnblockTime(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var coach = await _context.Coaches.FirstOrDefaultAsync(c => c.AppUserId == userId);
            
            var block = await _context.CoachUnavailabilities.FindAsync(id);
            if (block == null) return NotFound();
            if (block.CoachId != coach.Id) return BadRequest();

            _context.CoachUnavailabilities.Remove(block);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Zaman kilidi kaldırıldı." });
        }
        
        // ==========================================
        // 6. ÖĞRENCİ TARAFINDAN GÖRÜLEN TAKVİM (ÖNEMLİ)
        // ==========================================
        [HttpGet("{coachId}/public-schedule")]
        [AllowAnonymous]
        public async Task<IActionResult> GetCoachPublicSchedule(int coachId)
        {
            var fullSchedule = new List<PublicCoachScheduleDto>();

            // A. Özel Dersler -> "PrivateLesson"
            var privateLessons = await _context.LessonBookings
                .Where(b => b.CoachId == coachId && (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.Pending))
                .Select(b => new PublicCoachScheduleDto 
                {
                    StartTime = b.StartTime, EndTime = b.EndTime, Type = "PrivateLesson" 
                }).ToListAsync();
            fullSchedule.AddRange(privateLessons);

            // B. Grup Dersleri -> "GroupLesson" (BU EKSİKTİ, EKLENDİ)
            var groupLessons = await _context.GroupLessons
                .Where(g => g.CoachId == coachId && g.IsActive)
                .Select(g => new PublicCoachScheduleDto 
                {
                    StartTime = g.StartTime, EndTime = g.EndTime, Type = "GroupLesson" 
                }).ToListAsync();
            fullSchedule.AddRange(groupLessons);

            // C. Kapalı Saatler -> "Blocked"
            var blocks = await _context.CoachUnavailabilities
                .Where(u => u.CoachId == coachId)
                .Select(u => new PublicCoachScheduleDto 
                {
                    StartTime = u.StartTime, EndTime = u.EndTime, Type = "Blocked" 
                }).ToListAsync();
            fullSchedule.AddRange(blocks);

            return Ok(fullSchedule);
        }
        
        // ==========================================
        // 7. KOÇUN KENDİ TAM TAKVİMİ (Dersler + Bloklar)
        // ==========================================
        [HttpGet("my-full-schedule")]
        public async Task<IActionResult> GetMyFullSchedule()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var coach = await _context.Coaches.FirstOrDefaultAsync(c => c.AppUserId == userId);
            if (coach == null) return Unauthorized();

            // A. Özel Dersler
            var privateLessons = await _context.LessonBookings
                .Include(b => b.Student)
                .Where(b => b.CoachId == coach.Id && b.Status != BookingStatus.Cancelled)
                .Select(b => new 
                {
                    Id = b.Id, StartTime = b.StartTime, EndTime = b.EndTime, 
                    Type = "Lesson", // Koç takviminde yeşil
                    Title = b.Student.FirstName + " " + b.Student.LastName
                }).ToListAsync();

            // B. Grup Dersleri (BUNU DA GÖRMELİ)
            var groupLessons = await _context.GroupLessons
                .Where(g => g.CoachId == coach.Id && g.IsActive)
                .Select(g => new 
                {
                    Id = g.Id, StartTime = g.StartTime, EndTime = g.EndTime, 
                    Type = "GroupLesson", // Koç takviminde mavi (CSS'i ayarlamıştık)
                    Title = g.Title // "Ahmet (Grup)"
                }).ToListAsync();

            // C. Bloklar
            var blocks = await _context.CoachUnavailabilities
                .Where(u => u.CoachId == coach.Id)
                .Select(u => new 
                {
                    Id = u.Id, StartTime = u.StartTime, EndTime = u.EndTime, 
                    Type = "Block", 
                    Title = u.Reason ?? "Kapalı"
                }).ToListAsync();

            var fullSchedule = new List<object>();
            fullSchedule.AddRange(privateLessons);
            fullSchedule.AddRange(groupLessons);
            fullSchedule.AddRange(blocks);

            return Ok(fullSchedule);
        }
        
        // ==========================================
        // ÖĞRENCİ PORTFOLYOSU
        // (Kredi yükleme işlemleri CreditsController'dadır.)
        // ==========================================
        [HttpGet("my-students-portfolio")]
        public async Task<IActionResult> GetMyStudentsPortfolio()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var coach = await _context.Coaches.FirstOrDefaultAsync(c => c.AppUserId == userId);
            if (coach == null) return Unauthorized();

            var students = await (from user in _context.Users
                    join userRole in _context.UserRoles on user.Id equals userRole.UserId
                    join role in _context.Roles on userRole.RoleId equals role.Id
                    where role.Name == "Student"
                    select new MyStudentDto
                    {
                        StudentId = user.Id,
                        FullName = user.FirstName + " " + user.LastName,
                        Email = user.Email,
                        ProfileImageUrl = user.ProfileImageUrl,
                        CurrentCredits = user.LessonCredits,
                        GroupCredits = user.GroupCredits,
                        TCKN = user.TCKN,
                        Phone = user.PhoneNumber,
                        BirthDate = user.BirthDate,
                        Height = user.Height,
                        Weight = user.Weight,
                        Level = user.Level.ToString(), 
                        Hand = user.DominantHand.ToString(),
                        EmergencyContact = user.EmergencyContactName + " (" + user.EmergencyContactPhone + ")"
                    })
                .ToListAsync();

            return Ok(students);
        }
        
        // ==========================================
        // TURNUVA VE MAÇ YÖNETİMİ
        // ==========================================
        [HttpGet("tournaments")]
        public async Task<IActionResult> GetActiveTournaments()
        {
            return Ok(await _context.Tournaments.Where(t => t.IsActive).Select(t => new { t.Id, t.Name }).ToListAsync());
        }

        [HttpPost("add-match")]
        public async Task<IActionResult> AddMatch([FromBody] MatchDto request)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var coach = await _context.Coaches.FirstOrDefaultAsync(c => c.AppUserId == userId);

            var match = new Match
            {
                TournamentId = request.TournamentId,
                MatchDate = request.MatchDate,
                Player1Id = request.StudentId,
                Player2ExternalName = request.OpponentName,
                ScoreSet1 = request.ScoreSet1,
                ScoreSet2 = request.ScoreSet2,
                ScoreSet3 = request.ScoreSet3,
                RefereeCoachId = coach.Id,
                CoachNotes = request.CoachNotes,
                WinnerId = request.IsWinner ? request.StudentId : null 
            };

            _context.Matches.Add(match);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Maç eklendi." });
        }

        [HttpGet("student-matches/{studentId}")]
        public async Task<IActionResult> GetStudentMatches(string studentId)
        {
            var matches = await _context.Matches
                .Include(m => m.Tournament)
                .Where(m => m.Player1Id == studentId || m.Player2Id == studentId)
                .OrderByDescending(m => m.MatchDate)
                .Select(m => new MatchDto
                {
                    Id = m.Id,
                    TournamentName = m.Tournament != null ? m.Tournament.Name : "Bilinmiyor",
                    MatchDate = m.MatchDate,
                    OpponentName = m.Player1Id == studentId ? m.Player2ExternalName : "Rakip", 
                    ScoreSet1 = m.ScoreSet1, ScoreSet2 = m.ScoreSet2, ScoreSet3 = m.ScoreSet3,
                    CoachNotes = m.CoachNotes,
                    IsWinner = m.WinnerId == studentId
                }).ToListAsync();
            return Ok(matches);
        }

        [HttpDelete("delete-match/{id}")]
        public async Task<IActionResult> DeleteMatch(int id)
        {
            var match = await _context.Matches.FindAsync(id);
            if (match != null) { _context.Matches.Remove(match); await _context.SaveChangesAsync(); }
            return Ok();
        }
        
        [HttpPost("add-tournament")]
        public async Task<IActionResult> AddTournament([FromBody] CreateTournamentDto request)
        {
            var tournament = new Tournament
            {
                Name = request.Name, Category = request.Category,
                StartDate = request.StartDate, EndDate = request.EndDate, IsActive = true
            };
            _context.Tournaments.Add(tournament);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Turnuva eklendi.", id = tournament.Id });
        }
        
        [HttpPut("update-student-profile")]
        public async Task<IActionResult> UpdateStudentProfile([FromBody] UpdateStudentStatsDto model)
        {
            var student = await _userManager.FindByIdAsync(model.StudentId);
            // Eğitmen yalnızca öğrenci hesaplarının sporcu bilgilerini düzenleyebilir.
            if (student == null || !await _userManager.IsInRoleAsync(student, "Student")) return NotFound("Öğrenci bulunamadı.");

            student.Height = model.Height;
            student.Weight = model.Weight;
            student.BirthDate = model.BirthDate;
            if (Enum.TryParse<TennisLevel>(model.Level, out var level)) student.Level = level;
            if (Enum.TryParse<DominantHand>(model.Hand, out var hand)) student.DominantHand = hand;
            student.ConcurrencyStamp = Guid.NewGuid().ToString();

            await _userManager.UpdateAsync(student);
            return Ok(new { message = "Güncellendi." });
        }

        // ==========================================
        // KOÇ SEÇİM LİSTESİ (Frontend Dropdown)
        // ==========================================
        [HttpGet("select-list")]
        [AllowAnonymous] 
        public async Task<IActionResult> GetCoachesForSelection()
        {
            var coaches = await _context.Coaches
                .Include(c => c.AppUser)
                .Select(c => new { Id = c.Id, FullName = c.AppUser.FirstName + " " + c.AppUser.LastName })
                .ToListAsync();
            return Ok(coaches);
        }
        
        // ==========================================
        // 8. KOÇ TARAFINDAN MANUEL DERS EKLEME
        // ==========================================
        [HttpPost("manual-book")]
        public async Task<IActionResult> ManualBookStudent([FromBody] CoachManualBookingDto request)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var coach = await _context.Coaches.FirstOrDefaultAsync(c => c.AppUserId == userId);
            if (coach == null) return Unauthorized("Koç bulunamadı.");

            var student = await _context.Users.FirstOrDefaultAsync(u => u.Id == request.StudentId);
            if (student == null) return NotFound("Öğrenci bulunamadı.");

            var startUtc = AcademyClock.NormalizeToUtc(request.StartTime);
            var endUtc = AcademyClock.NormalizeToUtc(request.EndTime);

            if (endUtc <= startUtc) return BadRequest("Bitiş saati başlangıçtan sonra olmalıdır.");
            if (startUtc < DateTime.UtcNow) return BadRequest("Geçmiş zamana ders ekleyemezsiniz.");

            var isGroup = string.Equals(request.Type, "Group", StringComparison.OrdinalIgnoreCase);
            if (!isGroup && !string.Equals(request.Type, "Private", StringComparison.OrdinalIgnoreCase))
                return BadRequest("Geçersiz ders tipi.");

            // Öğrenci o saatte dolu mu?
            var studentBusyPrivate = await _context.LessonBookings
                .AnyAsync(b => b.StudentId == student.Id && b.Status != BookingStatus.Cancelled && b.Status != BookingStatus.Rejected
                               && b.StartTime < endUtc && b.EndTime > startUtc);
            var studentBusyGroup = await _context.GroupLessonRegistrations
                .AnyAsync(r => r.StudentId == student.Id && r.GroupLesson.IsActive
                               && r.GroupLesson.StartTime < endUtc && r.GroupLesson.EndTime > startUtc);
            if (studentBusyPrivate || studentBusyGroup)
                return BadRequest("Öğrencinin bu saat aralığında başka bir dersi var.");

            // Koçun kendi takviminde çakışma var mı?
            var coachBusyPrivate = await _context.LessonBookings
                .AnyAsync(b => b.CoachId == coach.Id && b.Status != BookingStatus.Cancelled && b.Status != BookingStatus.Rejected
                               && b.StartTime < endUtc && b.EndTime > startUtc);
            var coachBusyGroup = await _context.GroupLessons
                .AnyAsync(g => g.CoachId == coach.Id && g.IsActive && g.StartTime < endUtc && g.EndTime > startUtc);
            if (coachBusyPrivate || coachBusyGroup)
                return BadRequest("Bu saat aralığında takviminizde başka bir ders var.");

            var slotText = AcademyClock.ToLocal(startUtc).ToString("dd.MM.yyyy HH:mm");

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                if (isGroup)
                {
                    _credits.Apply(student, LessonType.Group, -1, CreditTransactionType.Booking, userId, CoachName(coach),
                        $"Eğitmenin eklediği grup dersi: {slotText}");

                    _context.GroupLessons.Add(new GroupLesson
                    {
                        CoachId = coach.Id,
                        Title = string.IsNullOrWhiteSpace(request.Title) ? $"{student.FirstName} {student.LastName} (Grup)" : request.Title.Trim(),
                        StartTime = startUtc,
                        EndTime = endUtc,
                        Capacity = 4,
                        CreditCost = 1,
                        IsActive = true,
                        Registrations = new List<GroupLessonRegistration>
                        {
                            new GroupLessonRegistration { StudentId = student.Id, RegistrationDate = DateTime.UtcNow }
                        }
                    });
                }
                else
                {
                    _credits.Apply(student, LessonType.Private, -1, CreditTransactionType.Booking, userId, CoachName(coach),
                        $"Eğitmenin eklediği özel ders: {slotText}");

                    _context.LessonBookings.Add(new LessonBooking
                    {
                        CoachId = coach.Id,
                        StudentId = student.Id,
                        StartTime = startUtc,
                        EndTime = endUtc,
                        Status = BookingStatus.Confirmed,
                        CreatedDate = DateTime.UtcNow
                    });
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                return Ok(new { message = "Ders oluşturuldu ve 1 kredi düşüldü." });
            }
            catch (CreditException ex)
            {
                await transaction.RollbackAsync();
                return BadRequest("Öğrencinin kredisi yetersiz. " + ex.Message);
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, "Ders oluşturulamadı. Lütfen tekrar deneyin.");
            }
        }
    }
}

using KirikkaleTenisAkademi.Application.Interfaces;
using KirikkaleTenisAkademi.Domain.Entities;
using KirikkaleTenisAkademi.Domain.Enums;
using KirikkaleTenisAkademi.Infrastructure.Persistence;

namespace KirikkaleTenisAkademi.Infrastructure.Services
{
    public class CreditService : ICreditService
    {
        private readonly AppDbContext _context;

        public CreditService(AppDbContext context)
        {
            _context = context;
        }

        public CreditTransaction Apply(
            AppUser student,
            LessonType creditType,
            int amount,
            CreditTransactionType type,
            string? performedByUserId,
            string performedByName,
            string? note = null,
            LessonPacket? packet = null)
        {
            if (amount == 0) throw new CreditException("Kredi miktarı sıfır olamaz.");

            var current = creditType == LessonType.Group ? student.GroupCredits : student.LessonCredits;
            var next = current + amount;
            if (next < 0)
            {
                var label = creditType == LessonType.Group ? "grup dersi" : "özel ders";
                throw new CreditException($"Yeterli {label} kredisi yok (mevcut: {current}).");
            }

            if (creditType == LessonType.Group) student.GroupCredits = next;
            else student.LessonCredits = next;

            var tx = new CreditTransaction
            {
                StudentId = student.Id,
                CreditType = creditType,
                Type = type,
                Amount = amount,
                BalanceAfter = next,
                PerformedByUserId = performedByUserId,
                PerformedByName = performedByName,
                LessonPacketId = packet?.Id,
                PacketName = packet?.Name,
                PacketPrice = packet?.Price,
                Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
                CreatedDate = DateTime.UtcNow
            };

            _context.CreditTransactions.Add(tx);
            return tx;
        }
    }
}

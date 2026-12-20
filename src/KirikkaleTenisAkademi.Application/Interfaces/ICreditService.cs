using KirikkaleTenisAkademi.Domain.Entities;
using KirikkaleTenisAkademi.Domain.Enums;

namespace KirikkaleTenisAkademi.Application.Interfaces
{
    public class CreditException : Exception
    {
        public CreditException(string message) : base(message) { }
    }

    public interface ICreditService
    {
        /// <summary>
        /// Öğrencinin bakiyesini değiştirir ve hareketi deftere ekler. SaveChanges çağırmaz;
        /// çağıran taraf aynı transaction içinde kaydeder. Bakiye eksiye düşecekse CreditException fırlatır.
        /// </summary>
        CreditTransaction Apply(
            AppUser student,
            LessonType creditType,
            int amount,
            CreditTransactionType type,
            string? performedByUserId,
            string performedByName,
            string? note = null,
            LessonPacket? packet = null);
    }
}

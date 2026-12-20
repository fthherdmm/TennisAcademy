using KirikkaleTenisAkademi.Domain.Entities;
using KirikkaleTenisAkademi.Domain.Enums;
using KirikkaleTenisAkademi.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KirikkaleTenisAkademi.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class LessonPacketsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public LessonPacketsController(AppDbContext context)
        {
            _context = context;
        }

        // 1. Satıştaki paketler (herkes görebilir; satış akademide elden yapılır)
        [HttpGet]
        public async Task<ActionResult<IEnumerable<LessonPacket>>> GetPackets()
        {
            return await _context.LessonPackets
                .Where(p => p.IsActive)
                .ToListAsync();
        }
        
        // Pasif paketler dahil tümü (yönetim ekranı için)
        [HttpGet("all")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<IEnumerable<LessonPacket>>> GetAllPackets()
        {
            return await _context.LessonPackets.OrderBy(p => p.Type).ThenBy(p => p.Price).ToListAsync();
        }

        [HttpPost]
        [Authorize(Roles = "Admin")] // Sadece Admin ekleyebilir
        public async Task<ActionResult<LessonPacket>> CreatePacket(LessonPacket packet)
        {
            _context.LessonPackets.Add(packet);
            await _context.SaveChangesAsync();

            return Ok(packet);
        }
        
        // PUT: api/LessonPackets/5/toggle-status
        [HttpPut("{id}/toggle-status")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var packet = await _context.LessonPackets.FindAsync(id);
            if (packet == null) return NotFound("Paket bulunamadı.");

            // Durumu tersine çevir (Aktifse Pasif, Pasifse Aktif yap)
            packet.IsActive = !packet.IsActive;
    
            await _context.SaveChangesAsync();
            return Ok(packet); // Güncel hali dön
        }

        // DELETE: api/LessonPackets/5
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeletePacket(int id)
        {
            var packet = await _context.LessonPackets.FindAsync(id);
            if (packet == null) return NotFound("Paket bulunamadı.");

            _context.LessonPackets.Remove(packet);
            await _context.SaveChangesAsync();

            return NoContent(); // 204 Başarılı ve içerik yok
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdatePacket(int id, [FromBody] LessonPacket packet)
        {
            if (id != packet.Id)
            {
                return BadRequest("ID uyuşmazlığı.");
            }

            // Veritabanındaki halini bulalım
            var existingPacket = await _context.LessonPackets.FindAsync(id);
            if (existingPacket == null) return NotFound("Paket bulunamadı.");

            // Alanları güncelle
            existingPacket.Name = packet.Name;
            existingPacket.Description = packet.Description;
            existingPacket.Price = packet.Price;
            existingPacket.CreditAmount = packet.CreditAmount;
            existingPacket.Type = packet.Type;
            existingPacket.IsActive = packet.IsActive;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.LessonPackets.Any(e => e.Id == id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            return NoContent();
        }
    }
}
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;

namespace VeterinerKlinikSistemi.Controllers
{
    [Authorize(Roles = "Veteriner")]
    public class VeterinerPanelController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public VeterinerPanelController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // VETERİNERİN KENDİ RANDEVULARI (GET: /VeterinerPanel)
        public async Task<IActionResult> Index(string? durum)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user?.Email == null) return Challenge();

            var veteriner = await _context.Veterinerler
                .Include(v => v.Klinik)
                .FirstOrDefaultAsync(v => v.Eposta.ToLower() == user.Email.ToLower());

            if (veteriner == null)
            {
                ViewBag.HataMesaji = "Bu kullanıcı e-postası ile eşleşen bir veteriner hekim kaydı bulunamadı.";
                return View(new List<Models.Randevu>());
            }

            var sorgu = _context.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Where(r => r.VeterinerId == veteriner.Id)
                .AsQueryable();

            if (!string.IsNullOrEmpty(durum))
            {
                sorgu = sorgu.Where(r => r.Durum == durum);
            }

            var randevular = await sorgu
                .OrderByDescending(r => r.RandevuTarihi)
                .ToListAsync();

            ViewBag.Veteriner = veteriner;
            ViewBag.SeciliDurum = durum;

            return View(randevular);
        }

        // ONAYLA / REDDET (POST: /VeterinerPanel/DurumGuncelle)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DurumGuncelle(int id, string yeniDurum)
        {
            var gecerliDurumlar = new[] { "Onaylandı", "Reddedildi" };
            if (!gecerliDurumlar.Contains(yeniDurum)) return BadRequest();

            var user = await _userManager.GetUserAsync(User);
            var veteriner = await _context.Veterinerler
                .FirstOrDefaultAsync(v => user != null && user.Email != null && v.Eposta.ToLower() == user.Email.ToLower());

            if (veteriner == null) return Forbid();

            var randevu = await _context.Randevular
                .FirstOrDefaultAsync(r => r.Id == id && r.VeterinerId == veteriner.Id);

            if (randevu == null) return NotFound();

            randevu.Durum = yeniDurum;
            await _context.SaveChangesAsync();

            TempData["Basari"] = $"Randevu durumu '{yeniDurum}' olarak güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        // RANDEVUYU TAMAMLA VE MUAYENE NOTU KAYDET (POST: /VeterinerPanel/MuayeneNotuKaydet)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MuayeneNotuKaydet(int id, string? muayeneNotu)
        {
            var user = await _userManager.GetUserAsync(User);
            var veteriner = await _context.Veterinerler
                .FirstOrDefaultAsync(v => user != null && user.Email != null && v.Eposta.ToLower() == user.Email.ToLower());

            if (veteriner == null) return Forbid();

            var randevu = await _context.Randevular
                .FirstOrDefaultAsync(r => r.Id == id && r.VeterinerId == veteriner.Id);

            if (randevu == null) return NotFound();

            randevu.Durum = "Tamamlandı";
            randevu.MuayeneNotu = muayeneNotu;
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Muayene notu kaydedildi ve randevu tamamlandı.";
            return RedirectToAction(nameof(Index));
        }
    }
}
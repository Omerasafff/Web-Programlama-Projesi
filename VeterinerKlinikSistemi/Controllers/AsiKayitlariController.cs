using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Controllers
{
    [Authorize]
    public class AsiKayitlariController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public AsiKayitlariController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // LİSTELEME (GET: /AsiKayitlari?hayvanId=1)
        public async Task<IActionResult> Index(int? hayvanId)
        {
            var userId = _userManager.GetUserId(User);

            var sorgu = _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .Where(a => a.EvcilHayvan != null && a.EvcilHayvan.SahipId == userId)
                .AsQueryable();

            if (hayvanId.HasValue)
            {
                sorgu = sorgu.Where(a => a.EvcilHayvanId == hayvanId.Value);
            }

            var kayitlar = await sorgu
                .OrderByDescending(a => a.UygulamaTarihi)
                .ToListAsync();

            ViewBag.Hayvanlar = await _context.EvcilHayvanlar
                .Where(e => e.SahipId == userId)
                .ToListAsync();
            ViewBag.SeciliHayvanId = hayvanId;

            return View(kayitlar);
        }

        // EKLEME SAYFASI (GET: /AsiKayitlari/Ekle)
        [HttpGet]
        public async Task<IActionResult> Ekle(int? hayvanId)
        {
            var userId = _userManager.GetUserId(User);
            var hayvanlar = await _context.EvcilHayvanlar
                .Where(e => e.SahipId == userId)
                .ToListAsync();

            if (!hayvanlar.Any())
            {
                TempData["Hata"] = "Aşı kaydı ekleyebilmek için önce bir evcil hayvan tanımlamalısınız.";
                return RedirectToAction("Ekle", "EvcilHayvanlar");
            }

            ViewBag.HayvanSelect = new SelectList(hayvanlar, "Id", "Ad", hayvanId);
            return View(new AsiKaydi { UygulamaTarihi = DateTime.Today });
        }

        // EKLEME İŞLEMİ (POST: /AsiKayitlari/Ekle)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(AsiKaydi asiKaydi)
        {
            var userId = _userManager.GetUserId(User);
            bool hayvanSahibiMi = await _context.EvcilHayvanlar
                .AnyAsync(e => e.Id == asiKaydi.EvcilHayvanId && e.SahipId == userId);

            if (!hayvanSahibiMi)
            {
                return Forbid();
            }
            if (asiKaydi.SonrakiTarih.HasValue && asiKaydi.SonrakiTarih.Value.Date < asiKaydi.UygulamaTarihi.Date)
            {
                ModelState.AddModelError(nameof(AsiKaydi.SonrakiTarih), "Sonraki doz tarihi, uygulama tarihinden önce olamaz.");
            }
            if (ModelState.IsValid)
            {
                asiKaydi.UygulamaTarihi = DateTime.SpecifyKind(asiKaydi.UygulamaTarihi, DateTimeKind.Utc);
                if (asiKaydi.SonrakiTarih.HasValue)
                {
                    asiKaydi.SonrakiTarih = DateTime.SpecifyKind(asiKaydi.SonrakiTarih.Value, DateTimeKind.Utc);
                }

                _context.AsiKayitlari.Add(asiKaydi);
                await _context.SaveChangesAsync();

                TempData["Basari"] = "Aşı kaydı başarıyla eklendi.";
                return RedirectToAction(nameof(Index), new { hayvanId = asiKaydi.EvcilHayvanId });
            }

            var hayvanlar = await _context.EvcilHayvanlar.Where(e => e.SahipId == userId).ToListAsync();
            ViewBag.HayvanSelect = new SelectList(hayvanlar, "Id", "Ad", asiKaydi.EvcilHayvanId);
            return View(asiKaydi);
        }

        // DÜZENLEME SAYFASI (GET: /AsiKayitlari/Duzenle/5)
        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var userId = _userManager.GetUserId(User);
            var kayit = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == id && a.EvcilHayvan != null && a.EvcilHayvan.SahipId == userId);

            if (kayit == null) return NotFound();

            var hayvanlar = await _context.EvcilHayvanlar.Where(e => e.SahipId == userId).ToListAsync();
            ViewBag.HayvanSelect = new SelectList(hayvanlar, "Id", "Ad", kayit.EvcilHayvanId);
            return View(kayit);
        }

        // DÜZENLEME İŞLEMİ (POST: /AsiKayitlari/Duzenle/5)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, AsiKaydi guncelKayit)
        {
            if (id != guncelKayit.Id) return BadRequest();

            var userId = _userManager.GetUserId(User);
            var mevcutKayit = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == id && a.EvcilHayvan != null && a.EvcilHayvan.SahipId == userId);

            if (mevcutKayit == null) return NotFound();

            bool yeniHayvanSahibiMi = await _context.EvcilHayvanlar
                .AnyAsync(e => e.Id == guncelKayit.EvcilHayvanId && e.SahipId == userId);

            if (!yeniHayvanSahibiMi) return Forbid();
            if (guncelKayit.SonrakiTarih.HasValue && guncelKayit.SonrakiTarih.Value.Date < guncelKayit.UygulamaTarihi.Date)
            {
                ModelState.AddModelError(nameof(AsiKaydi.SonrakiTarih), "Sonraki doz tarihi, uygulama tarihinden önce olamaz.");
            }
            if (ModelState.IsValid)
            {
                mevcutKayit.EvcilHayvanId = guncelKayit.EvcilHayvanId;
                mevcutKayit.AsiAdi = guncelKayit.AsiAdi;
                mevcutKayit.UygulamaTarihi = DateTime.SpecifyKind(guncelKayit.UygulamaTarihi, DateTimeKind.Utc);
                mevcutKayit.SonrakiTarih = guncelKayit.SonrakiTarih.HasValue
                    ? DateTime.SpecifyKind(guncelKayit.SonrakiTarih.Value, DateTimeKind.Utc)
                    : null;
                mevcutKayit.Notlar = guncelKayit.Notlar;

                await _context.SaveChangesAsync();
                TempData["Basari"] = "Aşı kaydı güncellendi.";
                return RedirectToAction(nameof(Index), new { hayvanId = mevcutKayit.EvcilHayvanId });
            }

            var hayvanlar = await _context.EvcilHayvanlar.Where(e => e.SahipId == userId).ToListAsync();
            ViewBag.HayvanSelect = new SelectList(hayvanlar, "Id", "Ad", guncelKayit.EvcilHayvanId);
            return View(guncelKayit);
        }

        // SİLME İŞLEMİ (POST: /AsiKayitlari/Sil/5)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var userId = _userManager.GetUserId(User);
            var kayit = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == id && a.EvcilHayvan != null && a.EvcilHayvan.SahipId == userId);

            if (kayit != null)
            {
                _context.AsiKayitlari.Remove(kayit);
                await _context.SaveChangesAsync();
                TempData["Basari"] = "Aşı kaydı silindi.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
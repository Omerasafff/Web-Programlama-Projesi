using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Controllers
{
    [Authorize]
    public class EvcilHayvanlarController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public EvcilHayvanlarController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // LİSTELEME (GET: /EvcilHayvanlar)
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var hayvanlar = await _context.EvcilHayvanlar
                .Where(e => e.SahipId == userId)
                .ToListAsync();

            return View(hayvanlar);
        }

        // EKLEME SAYFASI (GET: /EvcilHayvanlar/Ekle)
        [HttpGet]
        public IActionResult Ekle()
        {
            return View();
        }


        // EKLEME İŞLEMİ (POST: /EvcilHayvanlar/Ekle)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(EvcilHayvan evcilHayvan)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return Challenge();

            evcilHayvan.SahipId = userId;
            ModelState.Remove(nameof(EvcilHayvan.SahipId));

            if (ModelState.IsValid)
            {
                if (evcilHayvan.DogumTarihi.HasValue)
                {
                    evcilHayvan.DogumTarihi = DateTime.SpecifyKind(evcilHayvan.DogumTarihi.Value, DateTimeKind.Utc);
                }

                _context.EvcilHayvanlar.Add(evcilHayvan);
                await _context.SaveChangesAsync();

                TempData["Basari"] = "Evcil hayvanınız kaydedildi.";
                return RedirectToAction(nameof(Index));
            }

            return View(evcilHayvan);
        }
        // DÜZENLEME SAYFASI (GET: /EvcilHayvanlar/Duzenle/5)
        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var userId = _userManager.GetUserId(User);
            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(e => e.Id == id && e.SahipId == userId);

            if (hayvan == null)
            {
                return NotFound();
            }

            return View(hayvan);
        }

        // DÜZENLEME İŞLEMİ (POST: /EvcilHayvanlar/Duzenle/5)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, EvcilHayvan guncelHayvan)
        {
            if (id != guncelHayvan.Id) return BadRequest();

            var userId = _userManager.GetUserId(User);
            var mevcutHayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(e => e.Id == id && e.SahipId == userId);

            if (mevcutHayvan == null)
            {
                return NotFound();
            }

            ModelState.Remove(nameof(EvcilHayvan.SahipId));

            if (ModelState.IsValid)
            {
                mevcutHayvan.Ad = guncelHayvan.Ad;
                mevcutHayvan.Tur = guncelHayvan.Tur;
                mevcutHayvan.Irk = guncelHayvan.Irk;
                mevcutHayvan.Yas = guncelHayvan.Yas;
                mevcutHayvan.Kilo = guncelHayvan.Kilo;
                mevcutHayvan.DogumTarihi = guncelHayvan.DogumTarihi.HasValue
                    ? DateTime.SpecifyKind(guncelHayvan.DogumTarihi.Value, DateTimeKind.Utc)
                    : null;

                await _context.SaveChangesAsync();
                TempData["Basari"] = "Evcil hayvan bilgileri güncellendi.";
                return RedirectToAction(nameof(Index));
            }

            return View(guncelHayvan);
        }

        // SİLME İŞLEMİ (POST: /EvcilHayvanlar/Sil/5)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var userId = _userManager.GetUserId(User);
            var hayvan = await _context.EvcilHayvanlar
                .Include(e => e.Randevular)
                .FirstOrDefaultAsync(e => e.Id == id && e.SahipId == userId);

            if (hayvan != null)
            {
                if (hayvan.Randevular.Any())
                {
                    TempData["Hata"] = "Randevu kaydı bulunan evcil hayvan silinemez.";
                    return RedirectToAction(nameof(Index));
                }

                _context.EvcilHayvanlar.Remove(hayvan);
                await _context.SaveChangesAsync();
                TempData["Basari"] = "Kayıt silindi.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
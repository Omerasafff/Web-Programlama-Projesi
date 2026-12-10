using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Controllers
{
    [Authorize(Roles = "Admin")] // Sadece Admin rolündekiler erişebilir
    public class KliniklerController : Controller
    {
        private readonly ApplicationDbContext _context;

        public KliniklerController(ApplicationDbContext context)
        {
            _context = context;
        }

        // LİSTELEME (GET: /Klinikler)
        public async Task<IActionResult> Index()
        {
            var klinikler = await _context.Klinikler.ToListAsync();
            return View(klinikler);
        }

        // EKLEME SAYFASI (GET: /Klinikler/Ekle)
        [HttpGet]
        public IActionResult Ekle()
        {
            return View();
        }

        // EKLEME İŞLEMİ (POST: /Klinikler/Ekle)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(Klinik klinik)
        {
            if (ModelState.IsValid)
            {
                _context.Klinikler.Add(klinik);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(klinik);
        }

        // DÜZENLEME SAYFASI (GET: /Klinikler/Duzenle/5)
        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var klinik = await _context.Klinikler.FindAsync(id);
            if (klinik == null) return NotFound();

            return View(klinik);
        }

        // DÜZENLEME İŞLEMİ (POST: /Klinikler/Duzenle/5)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(Klinik klinik)
        {
            if (ModelState.IsValid)
            {
                _context.Klinikler.Update(klinik);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(klinik);
        }

        // SİLME İŞLEMİ (POST: /Klinikler/Sil/5)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var klinik = await _context.Klinikler.FindAsync(id);
            if (klinik != null)
            {
                _context.Klinikler.Remove(klinik);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
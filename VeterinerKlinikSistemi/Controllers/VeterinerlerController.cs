using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Controllers
{
    [Authorize(Roles = "Admin")]
    public class VeterinerlerController : Controller
    {
        private readonly ApplicationDbContext _context;

        public VeterinerlerController(ApplicationDbContext context)
        {
            _context = context;
        }

        // LİSTELEME (GET: /Veterinerler)
        public async Task<IActionResult> Index()
        {
            // Include ile ilişkili Klinik bilgisini de çekiyoruz
            var veterinerler = await _context.Veterinerler
                .Include(v => v.Klinik)
                .ToListAsync();
            return View(veterinerler);
        }

        // EKLEME SAYFASI (GET: /Veterinerler/Ekle)
        [HttpGet]
        public async Task<IActionResult> Ekle()
        {
            ViewBag.Klinikler = new SelectList(await _context.Klinikler.ToListAsync(), "Id", "Ad");
            return View();
        }

        // EKLEME İŞLEMİ (POST: /Veterinerler/Ekle)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(Veteriner veteriner)
        {
            if (ModelState.IsValid)
            {
                _context.Veterinerler.Add(veteriner);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            // Hata varsa açılır listeyi tekrar doldurup forma dön
            ViewBag.Klinikler = new SelectList(await _context.Klinikler.ToListAsync(), "Id", "Ad", veteriner.KlinikId);
            return View(veteriner);
        }

        // DÜZENLEME SAYFASI (GET: /Veterinerler/Duzenle/5)
        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var veteriner = await _context.Veterinerler.FindAsync(id);
            if (veteriner == null) return NotFound();

            ViewBag.Klinikler = new SelectList(await _context.Klinikler.ToListAsync(), "Id", "Ad", veteriner.KlinikId);
            return View(veteriner);
        }

        // DÜZENLEME İŞLEMİ (POST: /Veterinerler/Duzenle/5)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(Veteriner veteriner)
        {
            if (ModelState.IsValid)
            {
                _context.Veterinerler.Update(veteriner);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Klinikler = new SelectList(await _context.Klinikler.ToListAsync(), "Id", "Ad", veteriner.KlinikId);
            return View(veteriner);
        }

        // SİLME İŞLEMİ (POST: /Veterinerler/Sil/5)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var veteriner = await _context.Veterinerler.FindAsync(id);
            if (veteriner != null)
            {
                _context.Veterinerler.Remove(veteriner);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
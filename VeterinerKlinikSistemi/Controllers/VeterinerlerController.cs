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
            if (await _context.Randevular.AnyAsync(r => r.VeterinerId == id))
            {
                TempData["Hata"] = "Randevu kaydı bulunan veteriner hekim silinemez.";
                return RedirectToAction(nameof(Index));
            }

            var veteriner = await _context.Veterinerler.FindAsync(id);
            if (veteriner != null)
            {
                _context.Veterinerler.Remove(veteriner);
                await _context.SaveChangesAsync();
                TempData["Basari"] = "Veteriner hekim silindi.";
            }
            return RedirectToAction(nameof(Index));
        }
        // MÜSAİTLİK YÖNETİMİ SAYFASI (GET: /Veterinerler/Musaitlikler/5)
        [HttpGet]
        public async Task<IActionResult> Musaitlikler(int id)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.Musaitlikler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null) return NotFound();

            return View(veteriner);
        }

        // MÜSAİTLİK EKLEME (POST: /Veterinerler/MusaitlikEkle)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MusaitlikEkle(int veterinerId, DayOfWeek gun, TimeSpan baslangicSaati, TimeSpan bitisSaati)
        {
            if (baslangicSaati >= bitisSaati)
            {
                TempData["Hata"] = "Bitiş saati, başlangıç saatinden sonra olmalıdır.";
                return RedirectToAction(nameof(Musaitlikler), new { id = veterinerId });
            }

            // Aynı gün ve çakışan saat aralığı kontrolü
            bool cakismaVar = await _context.Set<VeterinerMusaitlik>()
                .AnyAsync(m => m.VeterinerId == veterinerId &&
                               m.Gun == gun &&
                               baslangicSaati < m.BitisSaati &&
                               bitisSaati > m.BaslangicSaati);

            if (cakismaVar)
            {
                TempData["Hata"] = "Seçilen gün ve saat aralığında zaten tanımlı bir müsaitlik var.";
                return RedirectToAction(nameof(Musaitlikler), new { id = veterinerId });
            }

            var yeniMusaitlik = new VeterinerMusaitlik
            {
                VeterinerId = veterinerId,
                Gun = gun,
                BaslangicSaati = baslangicSaati,
                BitisSaati = bitisSaati
            };

            _context.Set<VeterinerMusaitlik>().Add(yeniMusaitlik);
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Çalışma saati eklendi.";
            return RedirectToAction(nameof(Musaitlikler), new { id = veterinerId });
        }

        // MÜSAİTLİK SİLME (POST: /Veterinerler/MusaitlikSil)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MusaitlikSil(int id, int veterinerId)
        {
            var musaitlik = await _context.Set<VeterinerMusaitlik>().FindAsync(id);
            if (musaitlik != null)
            {
                _context.Set<VeterinerMusaitlik>().Remove(musaitlik);
                await _context.SaveChangesAsync();
                TempData["Basari"] = "Çalışma saati silindi.";
            }

            return RedirectToAction(nameof(Musaitlikler), new { id = veterinerId });
        }
        // HİZMET ATAMA SAYFASI (GET: /Veterinerler/Hizmetler/5)
        [HttpGet]
        public async Task<IActionResult> Hizmetler(int id)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.VeterinerHizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null) return NotFound();

            ViewBag.TumHizmetler = await _context.Hizmetler.ToListAsync();
            return View(veteriner);
        }

        // HİZMET ATAMA İŞLEMİ (POST: /Veterinerler/Hizmetler)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Hizmetler(int veterinerId, List<int> seciliHizmetIdleri)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.VeterinerHizmetler)
                .FirstOrDefaultAsync(v => v.Id == veterinerId);

            if (veteriner == null) return NotFound();

            // Önce bu veterinerin eski hizmet eşleşmelerini temizle
            _context.Set<VeterinerHizmet>().RemoveRange(veteriner.VeterinerHizmetler);

            // Seçilen checkbox'ları yeni kayıt olarak ekle
            if (seciliHizmetIdleri != null && seciliHizmetIdleri.Any())
            {
                foreach (var hizmetId in seciliHizmetIdleri)
                {
                    _context.Set<VeterinerHizmet>().Add(new VeterinerHizmet
                    {
                        VeterinerId = veterinerId,
                        HizmetId = hizmetId
                    });
                }
            }

            await _context.SaveChangesAsync();
            TempData["Basari"] = "Veterinerin verdiği hizmetler güncellendi.";

            return RedirectToAction(nameof(Hizmetler), new { id = veterinerId });
        }
    }
}
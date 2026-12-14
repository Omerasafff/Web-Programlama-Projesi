using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ApplicationDbContext _context;

        public HomeController(ILogger<HomeController> logger, ApplicationDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.ToplamKlinik = await _context.Klinikler.CountAsync();
            ViewBag.ToplamVeteriner = await _context.Veterinerler.CountAsync();
            ViewBag.ToplamHizmet = await _context.Hizmetler.CountAsync();
            ViewBag.ToplamRandevu = await _context.Randevular.CountAsync();
            ViewBag.BekleyenRandevu = await _context.Randevular.CountAsync(r => r.Durum == "Beklemede");

            if (User.IsInRole("Admin"))
            {
                ViewBag.SonBekleyenler = await _context.Randevular
                    .Include(r => r.EvcilHayvan)
                    .Include(r => r.Veteriner)
                    .Include(r => r.Hizmet)
                    .Where(r => r.Durum == "Beklemede")
                    .OrderBy(r => r.RandevuTarihi)
                    .Take(5)
                    .ToListAsync();
            }

            return View();
        }

        // ZİYARETÇİ VİTRİNİ: KLİNİKLERİMİZ (GET: /Home/Klinikler)
        [HttpGet]
        public async Task<IActionResult> Klinikler()
        {
            var klinikler = await _context.Klinikler
                .OrderBy(k => k.Ad)
                .ToListAsync();

            // Her klinikteki veteriner sayısını tek sorguda sözlüğe al
            ViewBag.VeterinerSayilari = await _context.Veterinerler
                .GroupBy(v => v.KlinikId)
                .ToDictionaryAsync(g => g.Key, g => g.Count());

            return View(klinikler);
        }

        // ZİYARETÇİ VİTRİNİ: VETERİNERLERİMİZ (GET: /Home/Veterinerler)
        [HttpGet]
        public async Task<IActionResult> Veterinerler(int? klinikId, string? arama)
        {
            var sorgu = _context.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.VeterinerHizmetler)
                    .ThenInclude(vh => vh.Hizmet)
                .Include(v => v.Musaitlikler)
                .AsQueryable();

            if (klinikId.HasValue)
            {
                sorgu = sorgu.Where(v => v.KlinikId == klinikId.Value);
            }

            if (!string.IsNullOrWhiteSpace(arama))
            {
                string kucukArama = arama.Trim().ToLower();
                sorgu = sorgu.Where(v =>
                    v.AdSoyad.ToLower().Contains(kucukArama) ||
                    v.UzmanlikAlani.ToLower().Contains(kucukArama));
            }

            var veterinerler = await sorgu
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();

            ViewBag.Klinikler = await _context.Klinikler.OrderBy(k => k.Ad).ToListAsync();
            ViewBag.SeciliKlinikId = klinikId;
            ViewBag.Arama = arama;

            return View(veterinerler);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
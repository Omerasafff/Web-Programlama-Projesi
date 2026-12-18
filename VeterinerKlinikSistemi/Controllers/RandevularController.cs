using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Controllers
{
    [Authorize]
    public class RandevularController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IKlinikServisi _klinikServisi;

        public RandevularController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            IKlinikServisi klinikServisi)
        {
            _context = context;
            _userManager = userManager;
            _klinikServisi = klinikServisi;
        }

        // ÜYENİN KENDİ RANDEVULARI (GET: /Randevular/Randevularim)
        public async Task<IActionResult> Randevularim()
        {
            var userId = _userManager.GetUserId(User);

            var randevular = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.Klinik)
                .Include(r => r.Hizmet)
                .Where(r => r.EvcilHayvan != null && r.EvcilHayvan.SahipId == userId)
                .OrderByDescending(r => r.RandevuTarihi)
                .ToListAsync();

            return View(randevular);
        }

        // RANDEVU ALMA SAYFASI (GET: /Randevular/RandevuAl)
        [HttpGet]
        public async Task<IActionResult> RandevuAl()
        {
            var userId = _userManager.GetUserId(User);
            var hayvanlar = await _context.EvcilHayvanlar
                .Where(e => e.SahipId == userId)
                .ToListAsync();

            if (!hayvanlar.Any())
            {
                TempData["Hata"] = "Randevu alabilmek için önce en az bir evcil hayvan eklemelisiniz.";
                return RedirectToAction("Ekle", "EvcilHayvanlar");
            }

            await DropdownlariDoldur(userId!);
            return View();
        }

        // RANDEVU ALMA İŞLEMİ (POST: /Randevular/RandevuAl) -> Ortak Servis Katmanını Kullanır
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RandevuAl(int evcilHayvanId, int veterinerId, int hizmetId, DateTime tarih, TimeSpan saat, string? notlar)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return Challenge();

            DateTime secilenZaman = tarih.Date.Add(saat);
            var sonuc = await _klinikServisi.RandevuOlusturAsync(
                userId, evcilHayvanId, veterinerId, hizmetId, secilenZaman, notlar);

            if (!sonuc.Basarili)
            {
                ModelState.AddModelError("", sonuc.Mesaj);
                await DropdownlariDoldur(userId);
                return View();
            }

            TempData["Basari"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Randevularim));
        }

        // RANDEVU İPTAL ETME (POST: /Randevular/IptalEt/5)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> IptalEt(int id)
        {
            var userId = _userManager.GetUserId(User);
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == id && r.EvcilHayvan != null && r.EvcilHayvan.SahipId == userId);

            if (randevu != null && randevu.Durum != "Tamamlandı")
            {
                randevu.Durum = "İptal Edildi";
                await _context.SaveChangesAsync();
                TempData["Basari"] = "Randevunuz iptal edildi.";
            }

            return RedirectToAction(nameof(Randevularim));
        }

        // ADMIN: TÜM RANDEVULARI LİSTELEME VE FİLTRELEME (GET: /Randevular/Yonetim)
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Yonetim(string? durum, int? veterinerId)
        {
            var sorgu = _context.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.Klinik)
                .Include(r => r.Hizmet)
                .AsQueryable();

            if (!string.IsNullOrEmpty(durum))
            {
                sorgu = sorgu.Where(r => r.Durum == durum);
            }

            if (veterinerId.HasValue)
            {
                sorgu = sorgu.Where(r => r.VeterinerId == veterinerId.Value);
            }

            var randevular = await sorgu
                .OrderByDescending(r => r.RandevuTarihi)
                .ToListAsync();

            ViewBag.KullaniciEpostalari = await _context.Users
                .ToDictionaryAsync(u => u.Id, u => u.Email ?? u.UserName ?? "-");

            ViewBag.Veterinerler = await _context.Veterinerler.OrderBy(v => v.AdSoyad).ToListAsync();
            ViewBag.SeciliDurum = durum;
            ViewBag.SeciliVeterinerId = veterinerId;

            return View(randevular);
        }

        // ADMIN: RANDEVU DURUMU GÜNCELLEME (POST: /Randevular/DurumGuncelle)
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DurumGuncelle(int id, string yeniDurum, string? durum, int? veterinerId)
        {

            var gecerliDurumlar = new[] { "Beklemede", "Onaylandı", "Tamamlandı", "Reddedildi", "İptal Edildi" };
            if (!gecerliDurumlar.Contains(yeniDurum))
            {
                TempData["Hata"] = "Geçersiz randevu durumu.";
                return RedirectToAction(nameof(Yonetim), new { durum, veterinerId });
            }

            var randevu = await _context.Randevular.FindAsync(id);
            if (randevu == null) return NotFound();

            randevu.Durum = yeniDurum;
            await _context.SaveChangesAsync();

            TempData["Basari"] = $"#{randevu.Id} numaralı randevunun durumu '{yeniDurum}' olarak güncellendi.";
            return RedirectToAction(nameof(Yonetim), new { durum, veterinerId });
        }
        // ADMIN: RANDEVU SİLME (POST: /Randevular/Sil)
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id, string? durum, int? veterinerId)
        {
            var randevu = await _context.Randevular.FindAsync(id);
            if (randevu != null)
            {
                _context.Randevular.Remove(randevu);
                await _context.SaveChangesAsync();
                TempData["Basari"] = $"#{id} numaralı randevu silindi.";
            }

            return RedirectToAction(nameof(Yonetim), new { durum, veterinerId });
        }

        // AJAX: SEÇİLEN KLİNİĞİN VETERİNERLERİNİ GETİR
        [HttpGet]
        public async Task<IActionResult> KlinigeGoreVeterinerler(int klinikId)
        {
            var veterinerler = await _context.Veterinerler
                .Where(v => v.KlinikId == klinikId)
                .OrderBy(v => v.AdSoyad)
                .Select(v => new
                {
                    id = v.Id,
                    adSoyad = v.AdSoyad,
                    uzmanlikAlani = v.UzmanlikAlani
                })
                .ToListAsync();

            return Json(veterinerler);
        }

        // AJAX: SEÇİLEN VETERİNERİN HİZMETLERİNİ VE ÇALIŞMA SAATLERİNİ GETİR
        [HttpGet]
        public async Task<IActionResult> VeterinerBilgileriGetir(int veterinerId)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.VeterinerHizmetler)
                    .ThenInclude(vh => vh.Hizmet)
                .Include(v => v.Musaitlikler)
                .FirstOrDefaultAsync(v => v.Id == veterinerId);

            if (veteriner == null) return NotFound();

            string GunAdi(DayOfWeek gun) => gun switch
            {
                DayOfWeek.Monday => "Pazartesi",
                DayOfWeek.Tuesday => "Salı",
                DayOfWeek.Wednesday => "Çarşamba",
                DayOfWeek.Thursday => "Perşembe",
                DayOfWeek.Friday => "Cuma",
                DayOfWeek.Saturday => "Cumartesi",
                DayOfWeek.Sunday => "Pazar",
                _ => gun.ToString()
            };

            var hizmetler = veteriner.VeterinerHizmetler
                .Where(vh => vh.Hizmet != null)
                .Select(vh => new
                {
                    id = vh.Hizmet!.Id,
                    ad = vh.Hizmet.Ad,
                    sureDakika = vh.Hizmet.SüreDakika,
                    ucret = vh.Hizmet.Ucret
                })
                .OrderBy(h => h.ad)
                .ToList();

            var musaitlikler = veteriner.Musaitlikler
                .OrderBy(m => m.Gun == DayOfWeek.Sunday ? 7 : (int)m.Gun)
                .ThenBy(m => m.BaslangicSaati)
                .Select(m => new
                {
                    gunAdi = GunAdi(m.Gun),
                    baslangic = m.BaslangicSaati.ToString(@"hh\:mm"),
                    bitis = m.BitisSaati.ToString(@"hh\:mm")
                })
                .ToList();

            return Json(new
            {
                adSoyad = veteriner.AdSoyad,
                uzmanlikAlani = veteriner.UzmanlikAlani,
                klinikAdi = veteriner.Klinik?.Ad ?? "-",
                hizmetler,
                musaitlikler
            });
        }

        private async Task DropdownlariDoldur(string userId)
        {
            ViewBag.Hayvanlar = await _context.EvcilHayvanlar
                .Where(e => e.SahipId == userId)
                .ToListAsync();

            ViewBag.Klinikler = await _context.Klinikler
                .OrderBy(k => k.Ad)
                .ToListAsync();
        }
    }
}
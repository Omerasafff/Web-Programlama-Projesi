using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Controllers
{
    [Authorize]
    public class RandevularController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public RandevularController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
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

        // RANDEVU ALMA İŞLEMİ (POST: /Randevular/RandevuAl)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RandevuAl(int evcilHayvanId, int veterinerId, int hizmetId, DateTime tarih, TimeSpan saat, string? notlar)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return Challenge();

            // 1. Evcil hayvan gerçekten bu üyeye mi ait?
            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(e => e.Id == evcilHayvanId && e.SahipId == userId);

            if (hayvan == null)
            {
                ModelState.AddModelError("", "Geçersiz evcil hayvan seçimi.");
                await DropdownlariDoldur(userId);
                return View();
            }

            // 2. Geçmiş tarih/saat kontrolü
            DateTime secilenZaman = tarih.Date.Add(saat);
            if (secilenZaman <= DateTime.Now)
            {
                ModelState.AddModelError("", "Geçmiş bir tarih veya saate randevu alınamaz.");
                await DropdownlariDoldur(userId);
                return View();
            }

            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
            {
                ModelState.AddModelError("", "Seçilen hizmet bulunamadı.");
                await DropdownlariDoldur(userId);
                return View();
            }

            // 3. Seçilen veteriner bu hizmeti veriyor mu?
            bool hizmetVeriyorMu = await _context.VeterinerHizmetler
                .AnyAsync(vh => vh.VeterinerId == veterinerId && vh.HizmetId == hizmetId);

            if (!hizmetVeriyorMu)
            {
                ModelState.AddModelError("", "Seçtiğiniz veteriner bu hizmeti vermemektedir.");
                await DropdownlariDoldur(userId);
                return View();
            }

            // 4. Veterinerin çalışma saatleri (müsaitlik) içinde mi?
            DayOfWeek secilenGun = secilenZaman.DayOfWeek;
            TimeSpan baslangicSaati = secilenZaman.TimeOfDay;
            TimeSpan bitisSaati = baslangicSaati.Add(TimeSpan.FromMinutes(hizmet.SüreDakika));

            bool musaitMi = await _context.VeterinerMusaitlikler.AnyAsync(m =>
                m.VeterinerId == veterinerId &&
                m.Gun == secilenGun &&
                baslangicSaati >= m.BaslangicSaati &&
                bitisSaati <= m.BitisSaati);

            if (!musaitMi)
            {
                ModelState.AddModelError("", "Seçtiğiniz gün ve saat aralığı veterinerin çalışma saatleri dışındadır.");
                await DropdownlariDoldur(userId);
                return View();
            }

            // 5. Aynı veterinerin o saat aralığında çakışan başka randevusu var mı?
            DateTime gunBasiUtc = DateTime.SpecifyKind(tarih.Date, DateTimeKind.Utc);
            DateTime gunSonuUtc = gunBasiUtc.AddDays(1);

            var oGunkuRandevular = await _context.Randevular
                .Include(r => r.Hizmet)
                .Where(r => r.VeterinerId == veterinerId &&
                            r.Durum != "İptal Edildi" &&
                            r.RandevuTarihi >= gunBasiUtc &&
                            r.RandevuTarihi < gunSonuUtc)
                .ToListAsync();

            bool cakismaVar = oGunkuRandevular.Any(r =>
            {
                TimeSpan mevcutBaslangic = r.RandevuTarihi.TimeOfDay;
                int mevcutSure = r.Hizmet?.SüreDakika ?? 30;
                TimeSpan mevcutBitis = mevcutBaslangic.Add(TimeSpan.FromMinutes(mevcutSure));

                return baslangicSaati < mevcutBitis && bitisSaati > mevcutBaslangic;
            });

            if (cakismaVar)
            {
                ModelState.AddModelError("", "Seçilen saat aralığında veterinerin başka bir randevusu bulunuyor. Lütfen farklı bir saat seçin.");
                await DropdownlariDoldur(userId);
                return View();
            }

            // Tüm kontroller geçti -> Randevuyu kaydet
            var yeniRandevu = new Randevu
            {
                EvcilHayvanId = evcilHayvanId,
                VeterinerId = veterinerId,
                HizmetId = hizmetId,
                RandevuTarihi = DateTime.SpecifyKind(secilenZaman, DateTimeKind.Utc),
                Durum = "Beklemede",
                Notlar = notlar
            };

            _context.Randevular.Add(yeniRandevu);
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Randevunuz başarıyla oluşturuldu.";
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

            // Randevu sahibi kullanıcıların e-postalarını tek sorguda sözlüğe al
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
            var gecerliDurumlar = new[] { "Beklemede", "Onaylandı", "Tamamlandı", "İptal Edildi" };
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
        // AJAX: SEÇİLEN KLİNİĞİN VETERİNERLERİNİ GETİR (GET: /Randevular/KlinigeGoreVeterinerler?klinikId=1)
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

        // AJAX: SEÇİLEN VETERİNERİN HİZMETLERİNİ VE ÇALIŞMA SAATLERİNİ GETİR (GET: /Randevular/VeterinerBilgileriGetir?veterinerId=1)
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

            // Sadece bu veterinerin verdiği hizmetler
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

            // Pazartesi'den Pazar'a sıralı çalışma saatleri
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
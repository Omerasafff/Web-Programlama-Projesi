using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;

namespace VeterinerKlinikSistemi.Controllers
{
    [ApiController]
    [Route("api")]
    public class VeterinerApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public VeterinerApiController(ApplicationDbContext context)
        {
            _context = context;
        }

        // 1. UZMANLIK ALANI VE KLİNİĞE GÖRE VETERİNER LİSTELEME (LINQ Where + Select)
        // Örnek: GET /api/veterinerler
        // Örnek: GET /api/veterinerler?uzmanlik=cerrahi&klinikId=1
        [HttpGet("veterinerler")]
        public async Task<IActionResult> VeterinerleriGetir([FromQuery] string? uzmanlik, [FromQuery] int? klinikId)
        {
            var sorgu = _context.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.VeterinerHizmetler)
                    .ThenInclude(vh => vh.Hizmet)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(uzmanlik))
            {
                string aranan = uzmanlik.Trim().ToLower();
                sorgu = sorgu.Where(v => v.UzmanlikAlani.ToLower().Contains(aranan));
            }

            if (klinikId.HasValue)
            {
                sorgu = sorgu.Where(v => v.KlinikId == klinikId.Value);
            }

            var sonuc = await sorgu
                .OrderBy(v => v.AdSoyad)
                .Select(v => new
                {
                    v.Id,
                    v.AdSoyad,
                    v.UzmanlikAlani,
                    v.Eposta,
                    v.Telefon,
                    Klinik = v.Klinik != null ? new { v.Klinik.Id, v.Klinik.Ad } : null,
                    Hizmetler = v.VeterinerHizmetler
                        .Where(vh => vh.Hizmet != null)
                        .Select(vh => new
                        {
                            vh.Hizmet!.Id,
                            vh.Hizmet.Ad,
                            SureDakika = vh.Hizmet.SüreDakika,
                            vh.Hizmet.Ucret
                        })
                        .ToList()
                })
                .ToListAsync();

            return Ok(new
            {
                toplam = sonuc.Count,
                veterinerler = sonuc
            });
        }

        // 2. KLİNİĞE GÖRE VERİLEN HİZMETLER (LINQ GroupBy)
        // Örnek: GET /api/klinikler/1/hizmetler
        [HttpGet("klinikler/{klinikId:int}/hizmetler")]
        public async Task<IActionResult> KlinigeGoreHizmetler(int klinikId)
        {
            var klinik = await _context.Klinikler.FindAsync(klinikId);
            if (klinik == null)
            {
                return NotFound(new { mesaj = $"{klinikId} numaralı klinik bulunamadı." });
            }

            var eslesmeler = await _context.VeterinerHizmetler
                .Include(vh => vh.Hizmet)
                .Include(vh => vh.Veteriner)
                .Where(vh => vh.Veteriner != null && vh.Veteriner.KlinikId == klinikId && vh.Hizmet != null)
                .ToListAsync();

            var hizmetler = eslesmeler
                .GroupBy(vh => vh.HizmetId)
                .Select(g => new
                {
                    HizmetId = g.Key,
                    Ad = g.First().Hizmet!.Ad,
                    Aciklama = g.First().Hizmet!.Aciklama,
                    SureDakika = g.First().Hizmet!.SüreDakika,
                    Ucret = g.First().Hizmet!.Ucret,
                    VerenVeterinerler = g
                        .Select(x => new { x.Veteriner!.Id, x.Veteriner.AdSoyad })
                        .OrderBy(v => v.AdSoyad)
                        .ToList()
                })
                .OrderBy(h => h.Ad)
                .ToList();

            return Ok(new
            {
                klinik = new { klinik.Id, klinik.Ad, klinik.Adres },
                toplamHizmet = hizmetler.Count,
                hizmetler
            });
        }

        // 3. TARİHE GÖRE DOLU / BOŞ RANDEVU SAATLERİ
        // Örnek: GET /api/randevular/durum?tarih=2026-12-16
        // Örnek: GET /api/randevular/durum?tarih=2026-12-16&veterinerId=1
        [HttpGet("randevular/durum")]
        public async Task<IActionResult> TariheGoreMusaitlik([FromQuery] DateTime? tarih, [FromQuery] int? veterinerId)
        {
            DateTime hedefTarih = (tarih ?? DateTime.Today).Date;
            DayOfWeek hedefGun = hedefTarih.DayOfWeek;

            DateTime gunBasiUtc = DateTime.SpecifyKind(hedefTarih, DateTimeKind.Utc);
            DateTime gunSonuUtc = gunBasiUtc.AddDays(1);

            var vetSorgu = _context.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.Musaitlikler)
                .AsQueryable();

            if (veterinerId.HasValue)
            {
                vetSorgu = vetSorgu.Where(v => v.Id == veterinerId.Value);
            }

            var veterinerler = await vetSorgu.OrderBy(v => v.AdSoyad).ToListAsync();

            var oGunkuRandevular = await _context.Randevular
                .Include(r => r.Hizmet)
                .Include(r => r.EvcilHayvan)
                .Where(r => r.Durum != "İptal Edildi" &&
                            r.RandevuTarihi >= gunBasiUtc &&
                            r.RandevuTarihi < gunSonuUtc)
                .ToListAsync();

            var sonuc = veterinerler.Select(v =>
            {
                var gunlukCalisma = v.Musaitlikler
                    .Where(m => m.Gun == hedefGun)
                    .OrderBy(m => m.BaslangicSaati)
                    .ToList();

                var vetRandevulari = oGunkuRandevular
                    .Where(r => r.VeterinerId == v.Id)
                    .OrderBy(r => r.RandevuTarihi)
                    .ToList();

                var doluSaatler = vetRandevulari.Select(r =>
                {
                    TimeSpan bas = r.RandevuTarihi.TimeOfDay;
                    int sure = r.Hizmet?.SüreDakika ?? 30;
                    TimeSpan bit = bas.Add(TimeSpan.FromMinutes(sure));

                    return new
                    {
                        baslangic = bas.ToString(@"hh\:mm"),
                        bitis = bit.ToString(@"hh\:mm"),
                        hizmet = r.Hizmet?.Ad ?? "-",
                        durum = r.Durum
                    };
                }).ToList();

                // 30 dakikalık boş saat dilimlerini hesapla
                var bosSaatler = new List<string>();
                foreach (var aralik in gunlukCalisma)
                {
                    var slotBaslangic = aralik.BaslangicSaati;
                    while (slotBaslangic.Add(TimeSpan.FromMinutes(30)) <= aralik.BitisSaati)
                    {
                        var slotBitis = slotBaslangic.Add(TimeSpan.FromMinutes(30));

                        bool doluMu = vetRandevulari.Any(r =>
                        {
                            var rBas = r.RandevuTarihi.TimeOfDay;
                            var rBit = rBas.Add(TimeSpan.FromMinutes(r.Hizmet?.SüreDakika ?? 30));
                            return slotBaslangic < rBit && slotBitis > rBas;
                        });

                        if (!doluMu)
                        {
                            bosSaatler.Add(slotBaslangic.ToString(@"hh\:mm"));
                        }

                        slotBaslangic = slotBitis;
                    }
                }

                return new
                {
                    veterinerId = v.Id,
                    adSoyad = v.AdSoyad,
                    uzmanlikAlani = v.UzmanlikAlani,
                    klinikAdi = v.Klinik?.Ad ?? "-",
                    calisiyorMu = gunlukCalisma.Any(),
                    calismaSaatleri = gunlukCalisma.Select(m => $"{m.BaslangicSaati:hh\\:mm} - {m.BitisSaati:hh\\:mm}").ToList(),
                    doluSaatler,
                    bosSaatler
                };
            }).ToList();

            return Ok(new
            {
                tarih = hedefTarih.ToString("yyyy-MM-dd"),
                gun = hedefGun.ToString(),
                veterinerDurumlari = sonuc
            });
        }

        // 4. GENEL SİSTEM İSTATİSTİKLERİ (LINQ GroupBy + Sum + Count)
        // Örnek: GET /api/istatistikler
        [HttpGet("istatistikler")]
        public async Task<IActionResult> Istatistikler()
        {
            var randevular = await _context.Randevular
                .Select(r => new
                {
                    r.Durum,
                    VeterinerAdi = r.Veteriner != null ? r.Veteriner.AdSoyad : "Bilinmiyor",
                    Ucret = r.Hizmet != null ? r.Hizmet.Ucret : 0
                })
                .ToListAsync();

            var durumDagilimi = randevular
                .GroupBy(r => r.Durum)
                .Select(g => new { durum = g.Key, adet = g.Count() })
                .OrderByDescending(x => x.adet)
                .ToList();

            var enYogunVeterinerler = randevular
                .Where(r => r.Durum != "İptal Edildi")
                .GroupBy(r => r.VeterinerAdi)
                .Select(g => new { veteriner = g.Key, randevuSayisi = g.Count() })
                .OrderByDescending(x => x.randevuSayisi)
                .Take(5)
                .ToList();

            var tamamlananGelir = randevular
                .Where(r => r.Durum == "Tamamlandı" || r.Durum == "Onaylandı")
                .Sum(r => r.Ucret);

            return Ok(new
            {
                toplamKlinik = await _context.Klinikler.CountAsync(),
                toplamVeteriner = await _context.Veterinerler.CountAsync(),
                toplamHizmet = await _context.Hizmetler.CountAsync(),
                toplamEvcilHayvan = await _context.EvcilHayvanlar.CountAsync(),
                toplamRandevu = randevular.Count,
                onayliVeTamamlananGelir = tamamlananGelir,
                durumDagilimi,
                enYogunVeterinerler
            });
        }
    }
}
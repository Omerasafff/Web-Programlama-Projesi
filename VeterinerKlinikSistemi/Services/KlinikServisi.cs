using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Models.DTOs;

namespace VeterinerKlinikSistemi.Services
{
    public class KlinikServisi : IKlinikServisi
    {
        private readonly ApplicationDbContext _context;

        public KlinikServisi(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<VeterinerListeYanitDto> VeterinerleriGetirAsync(string? uzmanlik, int? klinikId)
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
                .Select(v => new VeterinerDetayDto
                {
                    Id = v.Id,
                    AdSoyad = v.AdSoyad,
                    UzmanlikAlani = v.UzmanlikAlani,
                    Eposta = v.Eposta,
                    Telefon = v.Telefon,
                    Klinik = v.Klinik != null ? new KlinikOzetDto
                    {
                        Id = v.Klinik.Id,
                        Ad = v.Klinik.Ad,
                        Adres = v.Klinik.Adres
                    } : null,
                    Hizmetler = v.VeterinerHizmetler
                        .Where(vh => vh.Hizmet != null)
                        .Select(vh => new HizmetDto
                        {
                            Id = vh.Hizmet!.Id,
                            Ad = vh.Hizmet.Ad,
                            Aciklama = vh.Hizmet.Aciklama,
                            SureDakika = vh.Hizmet.SüreDakika,
                            Ucret = vh.Hizmet.Ucret
                        })
                        .ToList()
                })
                .ToListAsync();

            return new VeterinerListeYanitDto
            {
                Toplam = sonuc.Count,
                Veterinerler = sonuc
            };
        }

        public async Task<KlinikHizmetleriYanitDto?> KlinigeGoreHizmetleriGetirAsync(int klinikId)
        {
            var klinik = await _context.Klinikler.FindAsync(klinikId);
            if (klinik == null) return null;

            var eslesmeler = await _context.VeterinerHizmetler
                .Include(vh => vh.Hizmet)
                .Include(vh => vh.Veteriner)
                .Where(vh => vh.Veteriner != null && vh.Veteriner.KlinikId == klinikId && vh.Hizmet != null)
                .ToListAsync();

            var hizmetler = eslesmeler
                .GroupBy(vh => vh.HizmetId)
                .Select(g => new KlinikHizmetDetayDto
                {
                    HizmetId = g.Key,
                    Ad = g.First().Hizmet!.Ad,
                    Aciklama = g.First().Hizmet!.Aciklama,
                    SureDakika = g.First().Hizmet!.SüreDakika,
                    Ucret = g.First().Hizmet!.Ucret,
                    VerenVeterinerler = g
                        .Select(x => new VeterinerOzetDto
                        {
                            Id = x.Veteriner!.Id,
                            AdSoyad = x.Veteriner.AdSoyad
                        })
                        .OrderBy(v => v.AdSoyad)
                        .ToList()
                })
                .OrderBy(h => h.Ad)
                .ToList();

            return new KlinikHizmetleriYanitDto
            {
                Klinik = new KlinikOzetDto
                {
                    Id = klinik.Id,
                    Ad = klinik.Ad,
                    Adres = klinik.Adres
                },
                ToplamHizmet = hizmetler.Count,
                Hizmetler = hizmetler
            };
        }

        public async Task<TarihMusaitlikYanitDto> TariheGoreMusaitlikGetirAsync(DateTime tarih, int? veterinerId = null, int? hizmetId = null)
        {
            DateTime hedefTarih = tarih.Date;
            DayOfWeek hedefGun = hedefTarih.DayOfWeek;

            int slotSuresiDakika = 30;
            if (hizmetId.HasValue)
            {
                var hizmet = await _context.Hizmetler.FindAsync(hizmetId.Value);
                if (hizmet != null && hizmet.SüreDakika > 0)
                {
                    slotSuresiDakika = hizmet.SüreDakika;
                }
            }

            DateTime gunBasiUtc = DateTime.SpecifyKind(hedefTarih, DateTimeKind.Utc);
            DateTime gunSonuUtc = gunBasiUtc.AddDays(1);

            var vetSorgu = _context.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.Musaitlikler)
                .Include(v => v.VeterinerHizmetler)
                .AsQueryable();

            if (veterinerId.HasValue)
            {
                vetSorgu = vetSorgu.Where(v => v.Id == veterinerId.Value);
            }

            if (hizmetId.HasValue)
            {
                vetSorgu = vetSorgu.Where(v => v.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId.Value));
            }

            var veterinerler = await vetSorgu.OrderBy(v => v.AdSoyad).ToListAsync();

            var oGunkuRandevular = await _context.Randevular
                .Include(r => r.Hizmet)
                .Where(r => r.Durum != "İptal Edildi" &&
                            r.Durum != "Reddedildi" &&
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

                    return new DoluSaatDto
                    {
                        Baslangic = bas.ToString(@"hh\:mm"),
                        Bitis = bit.ToString(@"hh\:mm"),
                        Hizmet = r.Hizmet?.Ad ?? "-",
                        Durum = r.Durum
                    };
                }).ToList();

                var bosSaatler = new List<string>();
                foreach (var aralik in gunlukCalisma)
                {
                    var slotBaslangic = aralik.BaslangicSaati;
                    while (slotBaslangic.Add(TimeSpan.FromMinutes(slotSuresiDakika)) <= aralik.BitisSaati)
                    {
                        var slotBitis = slotBaslangic.Add(TimeSpan.FromMinutes(slotSuresiDakika));
                        DateTime adayZaman = hedefTarih.Add(slotBaslangic);

                        bool gecmisMi = adayZaman <= DateTime.Now;
                        bool doluMu = vetRandevulari.Any(r =>
                        {
                            var rBas = r.RandevuTarihi.TimeOfDay;
                            var rBit = rBas.Add(TimeSpan.FromMinutes(r.Hizmet?.SüreDakika ?? 30));
                            return slotBaslangic < rBit && slotBitis > rBas;
                        });

                        if (!gecmisMi && !doluMu)
                        {
                            bosSaatler.Add(slotBaslangic.ToString(@"hh\:mm"));
                        }

                        slotBaslangic = slotBaslangic.Add(TimeSpan.FromMinutes(30));
                    }
                }

                return new VeterinerMusaitlikDurumDto
                {
                    VeterinerId = v.Id,
                    AdSoyad = v.AdSoyad,
                    UzmanlikAlani = v.UzmanlikAlani,
                    KlinikAdi = v.Klinik?.Ad ?? "-",
                    CalisiyorMu = gunlukCalisma.Any(),
                    CalismaSaatleri = gunlukCalisma.Select(m => $"{m.BaslangicSaati:hh\\:mm} - {m.BitisSaati:hh\\:mm}").ToList(),
                    DoluSaatler = doluSaatler,
                    BosSaatler = bosSaatler
                };
            }).ToList();

            return new TarihMusaitlikYanitDto
            {
                Tarih = hedefTarih.ToString("yyyy-MM-dd"),
                Gun = hedefGun.ToString(),
                VeterinerDurumlari = sonuc
            };
        }

        public async Task<RandevuSonucDto> RandevuOlusturAsync(
            string sahipUserId,
            int evcilHayvanId,
            int veterinerId,
            int hizmetId,
            DateTime randevuZamani,
            string? notlar)
        {
            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(e => e.Id == evcilHayvanId && e.SahipId == sahipUserId);

            if (hayvan == null)
            {
                return new RandevuSonucDto { Basarili = false, Mesaj = "Geçersiz evcil hayvan seçimi veya bu hayvan size ait değil." };
            }

            if (randevuZamani <= DateTime.Now)
            {
                return new RandevuSonucDto { Basarili = false, Mesaj = "Geçmiş bir tarih veya saate randevu alınamaz." };
            }

            var veteriner = await _context.Veterinerler.FindAsync(veterinerId);
            if (veteriner == null)
            {
                return new RandevuSonucDto { Basarili = false, Mesaj = "Seçilen veteriner hekim bulunamadı." };
            }

            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
            {
                return new RandevuSonucDto { Basarili = false, Mesaj = "Seçilen hizmet bulunamadı." };
            }

            bool hizmetVeriyorMu = await _context.VeterinerHizmetler
                .AnyAsync(vh => vh.VeterinerId == veterinerId && vh.HizmetId == hizmetId);

            if (!hizmetVeriyorMu)
            {
                return new RandevuSonucDto { Basarili = false, Mesaj = $"{veteriner.AdSoyad} seçilen '{hizmet.Ad}' hizmetini vermemektedir." };
            }

            DayOfWeek secilenGun = randevuZamani.DayOfWeek;
            TimeSpan baslangicSaati = randevuZamani.TimeOfDay;
            TimeSpan bitisSaati = baslangicSaati.Add(TimeSpan.FromMinutes(hizmet.SüreDakika));

            bool musaitMi = await _context.VeterinerMusaitlikler.AnyAsync(m =>
                m.VeterinerId == veterinerId &&
                m.Gun == secilenGun &&
                baslangicSaati >= m.BaslangicSaati &&
                bitisSaati <= m.BitisSaati);

            if (!musaitMi)
            {
                return new RandevuSonucDto { Basarili = false, Mesaj = "Seçtiğiniz gün ve saat aralığı veterinerin çalışma saatleri dışındadır." };
            }

            DateTime gunBasiUtc = DateTime.SpecifyKind(randevuZamani.Date, DateTimeKind.Utc);
            DateTime gunSonuUtc = gunBasiUtc.AddDays(1);

            var oGunkuRandevular = await _context.Randevular
                .Include(r => r.Hizmet)
                .Where(r => r.VeterinerId == veterinerId &&
                            r.Durum != "İptal Edildi" &&
                            r.Durum != "Reddedildi" &&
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
                return new RandevuSonucDto { Basarili = false, Mesaj = "Seçilen saat aralığında veterinerin başka bir randevusu bulunuyor." };
            }

            var yeniRandevu = new Randevu
            {
                EvcilHayvanId = evcilHayvanId,
                VeterinerId = veterinerId,
                HizmetId = hizmetId,
                RandevuTarihi = DateTime.SpecifyKind(randevuZamani, DateTimeKind.Utc),
                Durum = "Beklemede",
                Notlar = notlar
            };

            _context.Randevular.Add(yeniRandevu);
            await _context.SaveChangesAsync();

            return new RandevuSonucDto
            {
                Basarili = true,
                Mesaj = "Randevunuz 'Beklemede' durumunda başarıyla oluşturuldu.",
                RandevuId = yeniRandevu.Id,
                EvcilHayvanAdi = hayvan.Ad,
                VeterinerAdi = veteriner.AdSoyad,
                HizmetAdi = hizmet.Ad,
                RandevuTarihi = randevuZamani.ToString("yyyy-MM-dd HH:mm"),
                Durum = yeniRandevu.Durum
            };
        }

        public async Task<EvcilHayvanAsiGecmisiYanitDto?> HayvanAsiTakvimiGetirAsync(int hayvanId, string? sahipUserId = null)
        {
            var sorgu = _context.EvcilHayvanlar.AsQueryable();
            if (!string.IsNullOrEmpty(sahipUserId))
            {
                sorgu = sorgu.Where(e => e.SahipId == sahipUserId);
            }

            var hayvan = await sorgu.FirstOrDefaultAsync(e => e.Id == hayvanId);
            if (hayvan == null) return null;

            return await AsiGecmisiOlusturAsync(hayvan);
        }

        public async Task<EvcilHayvanAsiGecmisiYanitDto?> HayvanAdiylaAsiTakvimiGetirAsync(string sahipUserId, string hayvanAdi)
        {
            string aranan = hayvanAdi.Trim().ToLower();
            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(e => e.SahipId == sahipUserId && e.Ad.ToLower() == aranan);

            if (hayvan == null) return null;

            return await AsiGecmisiOlusturAsync(hayvan);
        }

        private async Task<EvcilHayvanAsiGecmisiYanitDto> AsiGecmisiOlusturAsync(EvcilHayvan hayvan)
        {
            var asilar = await _context.AsiKayitlari
                .Where(a => a.EvcilHayvanId == hayvan.Id)
                .OrderByDescending(a => a.UygulamaTarihi)
                .ToListAsync();

            var liste = asilar.Select(a =>
            {
                string etiket = "Tamamlandı";
                if (a.SonrakiTarih.HasValue)
                {
                    etiket = a.SonrakiTarih.Value.Date >= DateTime.Today
                        ? $"Yaklaşan Doz ({a.SonrakiTarih.Value:dd.MM.yyyy})"
                        : $"Gecikmiş Doz ({a.SonrakiTarih.Value:dd.MM.yyyy})";
                }

                return new AsiKaydiDto
                {
                    Id = a.Id,
                    EvcilHayvanId = hayvan.Id,
                    EvcilHayvanAdi = hayvan.Ad,
                    AsiAdi = a.AsiAdi,
                    UygulamaTarihi = a.UygulamaTarihi.ToString("yyyy-MM-dd"),
                    SonrakiTarih = a.SonrakiTarih?.ToString("yyyy-MM-dd"),
                    Notlar = a.Notlar,
                    DurumEtiketi = etiket
                };
            }).ToList();

            return new EvcilHayvanAsiGecmisiYanitDto
            {
                HayvanId = hayvan.Id,
                HayvanAdi = hayvan.Ad,
                Tur = hayvan.Tur,
                ToplamKayit = liste.Count,
                Asilar = liste
            };
        }

        public async Task<IstatistikYanitDto> SistemIstatistikleriGetirAsync()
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
                .Select(g => new DurumSayisiDto { Durum = g.Key, Adet = g.Count() })
                .OrderByDescending(x => x.Adet)
                .ToList();

            var enYogunVeterinerler = randevular
                .Where(r => r.Durum != "İptal Edildi" && r.Durum != "Reddedildi")
                .GroupBy(r => r.VeterinerAdi)
                .Select(g => new VeterinerYogunlukDto { Veteriner = g.Key, RandevuSayisi = g.Count() })
                .OrderByDescending(x => x.RandevuSayisi)
                .Take(5)
                .ToList();

            var tamamlananGelir = randevular
                .Where(r => r.Durum == "Tamamlandı" || r.Durum == "Onaylandı")
                .Sum(r => r.Ucret);

            return new IstatistikYanitDto
            {
                ToplamKlinik = await _context.Klinikler.CountAsync(),
                ToplamVeteriner = await _context.Veterinerler.CountAsync(),
                ToplamHizmet = await _context.Hizmetler.CountAsync(),
                ToplamEvcilHayvan = await _context.EvcilHayvanlar.CountAsync(),
                ToplamRandevu = randevular.Count,
                OnayliVeTamamlananGelir = tamamlananGelir,
                DurumDagilimi = durumDagilimi,
                EnYogunVeterinerler = enYogunVeterinerler
            };
        }
    }
}
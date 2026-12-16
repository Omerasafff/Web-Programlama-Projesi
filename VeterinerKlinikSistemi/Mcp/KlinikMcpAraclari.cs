using System.ComponentModel;
using System.Security.Claims;
using System.Text.Json;
using ModelContextProtocol.Server;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Mcp
{
    [McpServerToolType]
    public class KlinikMcpAraclari
    {
        private readonly IKlinikServisi _klinikServisi;
        private readonly IHttpContextAccessor _httpContextAccessor;

        private static readonly JsonSerializerOptions JsonAyarlari = new()
        {
            WriteIndented = true
        };

        public KlinikMcpAraclari(IKlinikServisi klinikServisi, IHttpContextAccessor httpContextAccessor)
        {
            _klinikServisi = klinikServisi;
            _httpContextAccessor = httpContextAccessor;
        }

        private string AktifKullaniciIdGetir()
        {
            var userId = _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                throw new UnauthorizedAccessException("Yetkisiz erişim: MCP isteği için geçerli bir kullanıcı kimliği bulunamadı.");
            }
            return userId;
        }

        [McpServerTool(Name = "uygun_saatler")]
        [Description("Belirtilen hizmet ID ve tarihe göre çalışan veteriner hekimleri ve uygun (boş) randevu saatlerini listeler.")]
        public async Task<string> UygunSaatleriGetir(
            [Description("Hizmet ID numarası (ör. 1: Genel Muayene, 2: Karma Aşı Uygulaması)")] int hizmetId,
            [Description("Sorgulanacak tarih (YYYY-AA-GG formatında, ör. 2026-12-18)")] string tarih)
        {
            AktifKullaniciIdGetir();

            if (!DateTime.TryParse(tarih, out var hedefTarih))
            {
                return "Geçersiz tarih formatı. Lütfen tarihi YYYY-AA-GG formatında girin (ör. 2026-12-18).";
            }

            var sonuc = await _klinikServisi.TariheGoreMusaitlikGetirAsync(hedefTarih.Date, null, hizmetId);
            return JsonSerializer.Serialize(sonuc, JsonAyarlari);
        }

        [McpServerTool(Name = "asi_takvimi")]
        [Description("Oturum açmış kullanıcıya ait evcil hayvanın geçmiş ve yaklaşan aşı takvimini döndürür.")]
        public async Task<string> AsiTakvimiGetir(
            [Description("Evcil hayvanın adı (ör. Pamuk)")] string hayvanAdi)
        {
            var userId = AktifKullaniciIdGetir();

            if (string.IsNullOrWhiteSpace(hayvanAdi))
            {
                return "Lütfen sorgulanacak evcil hayvanın adını belirtin.";
            }

            var sonuc = await _klinikServisi.HayvanAdiylaAsiTakvimiGetirAsync(userId, hayvanAdi);
            if (sonuc == null)
            {
                return $"Hesabınıza kayıtlı '{hayvanAdi}' isminde bir evcil hayvan bulunamadı.";
            }

            return JsonSerializer.Serialize(sonuc, JsonAyarlari);
        }

        [McpServerTool(Name = "randevu_olustur")]
        [Description("Oturum açmış kullanıcının evcil hayvanı için 'Beklemede' durumunda yeni randevu oluşturur; çalışma saati veya çakışma hatası varsa sebebini döndürür.")]
        public async Task<string> RandevuOlustur(
            [Description("Randevu alınacak evcil hayvanın ID numarası")] int evcilHayvanId,
            [Description("Veteriner hekimin ID numarası")] int veterinerId,
            [Description("Alınacak hizmetin ID numarası")] int hizmetId,
            [Description("Randevu tarihi ve saati (YYYY-AA-GG HH:mm formatında, ör. 2026-12-18 10:30)")] string randevuTarihi,
            [Description("Varsa randevu ile ilgili ek not")] string? notlar = null)
        {
            var userId = AktifKullaniciIdGetir();

            if (!DateTime.TryParse(randevuTarihi, out var secilenZaman))
            {
                return "Geçersiz tarih/saat formatı. Lütfen 'YYYY-AA-GG HH:mm' formatında girin (ör. 2026-12-18 10:30).";
            }

            var sonuc = await _klinikServisi.RandevuOlusturAsync(
                userId, evcilHayvanId, veterinerId, hizmetId, secilenZaman, notlar);

            return JsonSerializer.Serialize(sonuc, JsonAyarlari);
        }
    }
}
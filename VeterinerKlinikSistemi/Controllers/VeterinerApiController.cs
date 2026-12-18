using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.Models.DTOs;
using VeterinerKlinikSistemi.Services;

namespace VeterinerKlinikSistemi.Controllers
{
    [ApiController]
    [Route("api")]
    public class VeterinerApiController : ControllerBase
    {
        private readonly IKlinikServisi _klinikServisi;
        private readonly UserManager<IdentityUser> _userManager;

        public VeterinerApiController(IKlinikServisi klinikServisi, UserManager<IdentityUser> userManager)
        {
            _klinikServisi = klinikServisi;
            _userManager = userManager;
        }

        // 1. UZMANLIK ALANI VE KLİNİĞE GÖRE VETERİNER LİSTELEME
        // GET /api/veterinerler?uzmanlik=dahiliye&klinikId=1
        [HttpGet("veterinerler")]
        [ProducesResponseType(typeof(VeterinerListeYanitDto), StatusCodes.Status200OK)]
        public async Task<ActionResult<VeterinerListeYanitDto>> VeterinerleriGetir(
            [FromQuery] string? uzmanlik,
            [FromQuery] int? klinikId)
        {
            if (klinikId.HasValue && klinikId.Value <= 0)
            {
                return BadRequest(new { mesaj = "klinikId pozitif bir tam sayı olmalıdır." });
            }

            var sonuc = await _klinikServisi.VeterinerleriGetirAsync(uzmanlik, klinikId);
            return Ok(sonuc);
        }

        // 2. KLİNİĞE GÖRE VERİLEN HİZMETLER (LINQ GroupBy)
        // GET /api/klinikler/1/hizmetler
        [HttpGet("klinikler/{klinikId:int}/hizmetler")]
        [ProducesResponseType(typeof(KlinikHizmetleriYanitDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<KlinikHizmetleriYanitDto>> KlinigeGoreHizmetler(int klinikId)
        {
            var sonuc = await _klinikServisi.KlinigeGoreHizmetleriGetirAsync(klinikId);
            if (sonuc == null)
            {
                return NotFound(new { mesaj = $"{klinikId} numaralı klinik bulunamadı." });
            }

            return Ok(sonuc);
        }

        // 3. TARİHE GÖRE DOLU / BOŞ RANDEVU SAATLERİ
        // GET /api/randevular/durum?tarih=2026-12-18&veterinerId=1&hizmetId=1
        [HttpGet("randevular/durum")]
        [ProducesResponseType(typeof(TarihMusaitlikYanitDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<TarihMusaitlikYanitDto>> TariheGoreMusaitlik(
            [FromQuery] DateTime? tarih,
            [FromQuery] int? veterinerId,
            [FromQuery] int? hizmetId)
        {
            if (veterinerId.HasValue && veterinerId.Value <= 0)
            {
                return BadRequest(new { mesaj = "veterinerId pozitif bir tam sayı olmalıdır." });
            }

            DateTime hedefTarih = (tarih ?? DateTime.Today).Date;
            var sonuc = await _klinikServisi.TariheGoreMusaitlikGetirAsync(hedefTarih, veterinerId, hizmetId);
            return Ok(sonuc);
        }

        // 4. EVCİL HAYVANIN AŞI GEÇMİŞİ VE TAKVİMİ
        // GET /api/evcil-hayvanlar/1/asilar
        // 4. EVCİL HAYVANIN AŞI GEÇMİŞİ VE TAKVİMİ (Yetki Korumalı)
        // GET /api/evcil-hayvanlar/1/asilar
        [Authorize]
        [HttpGet("evcil-hayvanlar/{hayvanId:int}/asilar")]
        [ProducesResponseType(typeof(EvcilHayvanAsiGecmisiYanitDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<EvcilHayvanAsiGecmisiYanitDto>> HayvanAsilariGetir(int hayvanId)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            bool yetkiliRol = User.IsInRole("Admin") || User.IsInRole("Veteriner");
            var sonuc = await _klinikServisi.HayvanAsiTakvimiGetirAsync(hayvanId, yetkiliRol ? null : userId);
            if (sonuc == null)
            {
                return NotFound(new { mesaj = $"{hayvanId} numaralı evcil hayvan bulunamadı veya bu kayda erişim yetkiniz yok." });
            }

            return Ok(sonuc);
        }
        // 5. YENİ RANDEVU OLUŞTURMA (201 Created / 400 Bad Request)
        // POST /api/randevular
        [Authorize]
        [HttpPost("randevular")]
        [ProducesResponseType(typeof(RandevuSonucDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(RandevuSonucDto), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<RandevuSonucDto>> RandevuOlustur([FromBody] RandevuOlusturIstekDto istek)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var sonuc = await _klinikServisi.RandevuOlusturAsync(
                userId,
                istek.EvcilHayvanId,
                istek.VeterinerId,
                istek.HizmetId,
                istek.RandevuTarihi,
                istek.Notlar);

            if (!sonuc.Basarili)
            {
                return BadRequest(sonuc);
            }

            return StatusCode(StatusCodes.Status201Created, sonuc);
        }

        // 6. GENEL SİSTEM İSTATİSTİKLERİ
        // GET /api/istatistikler
        [HttpGet("istatistikler")]
        [ProducesResponseType(typeof(IstatistikYanitDto), StatusCodes.Status200OK)]
        public async Task<ActionResult<IstatistikYanitDto>> Istatistikler()
        {
            var sonuc = await _klinikServisi.SistemIstatistikleriGetirAsync();
            return Ok(sonuc);
        }
    }
}
using VeterinerKlinikSistemi.Models.DTOs;

namespace VeterinerKlinikSistemi.Services
{
    public interface IKlinikServisi
    {
        Task<VeterinerListeYanitDto> VeterinerleriGetirAsync(string? uzmanlik, int? klinikId);
        Task<KlinikHizmetleriYanitDto?> KlinigeGoreHizmetleriGetirAsync(int klinikId);
        Task<TarihMusaitlikYanitDto> TariheGoreMusaitlikGetirAsync(DateTime tarih, int? veterinerId = null, int? hizmetId = null);
        Task<RandevuSonucDto> RandevuOlusturAsync(string sahipUserId, int evcilHayvanId, int veterinerId, int hizmetId, DateTime randevuZamani, string? notlar);
        Task<EvcilHayvanAsiGecmisiYanitDto?> HayvanAsiTakvimiGetirAsync(int hayvanId, string? sahipUserId = null);
        Task<EvcilHayvanAsiGecmisiYanitDto?> HayvanAdiylaAsiTakvimiGetirAsync(string sahipUserId, string hayvanAdi);
        Task<IstatistikYanitDto> SistemIstatistikleriGetirAsync();
    }
}
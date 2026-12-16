namespace VeterinerKlinikSistemi.Models.DTOs
{
    public class KlinikOzetDto
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string Adres { get; set; } = string.Empty;
    }

    public class HizmetDto
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string? Aciklama { get; set; }
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
    }

    public class VeterinerOzetDto
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
    }

    public class VeterinerDetayDto
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public string Eposta { get; set; } = string.Empty;
        public string? Telefon { get; set; }
        public KlinikOzetDto? Klinik { get; set; }
        public List<HizmetDto> Hizmetler { get; set; } = new();
    }

    public class VeterinerListeYanitDto
    {
        public int Toplam { get; set; }
        public List<VeterinerDetayDto> Veterinerler { get; set; } = new();
    }

    public class KlinikHizmetDetayDto
    {
        public int HizmetId { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string? Aciklama { get; set; }
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
        public List<VeterinerOzetDto> VerenVeterinerler { get; set; } = new();
    }

    public class KlinikHizmetleriYanitDto
    {
        public KlinikOzetDto Klinik { get; set; } = new();
        public int ToplamHizmet { get; set; }
        public List<KlinikHizmetDetayDto> Hizmetler { get; set; } = new();
    }

    public class DoluSaatDto
    {
        public string Baslangic { get; set; } = string.Empty;
        public string Bitis { get; set; } = string.Empty;
        public string Hizmet { get; set; } = string.Empty;
        public string Durum { get; set; } = string.Empty;
    }

    public class VeterinerMusaitlikDurumDto
    {
        public int VeterinerId { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public string KlinikAdi { get; set; } = string.Empty;
        public bool CalisiyorMu { get; set; }
        public List<string> CalismaSaatleri { get; set; } = new();
        public List<DoluSaatDto> DoluSaatler { get; set; } = new();
        public List<string> BosSaatler { get; set; } = new();
    }

    public class TarihMusaitlikYanitDto
    {
        public string Tarih { get; set; } = string.Empty;
        public string Gun { get; set; } = string.Empty;
        public List<VeterinerMusaitlikDurumDto> VeterinerDurumlari { get; set; } = new();
    }

    public class AsiKaydiDto
    {
        public int Id { get; set; }
        public int EvcilHayvanId { get; set; }
        public string EvcilHayvanAdi { get; set; } = string.Empty;
        public string AsiAdi { get; set; } = string.Empty;
        public string UygulamaTarihi { get; set; } = string.Empty;
        public string? SonrakiTarih { get; set; }
        public string? Notlar { get; set; }
        public string DurumEtiketi { get; set; } = string.Empty;
    }

    public class EvcilHayvanAsiGecmisiYanitDto
    {
        public int HayvanId { get; set; }
        public string HayvanAdi { get; set; } = string.Empty;
        public string Tur { get; set; } = string.Empty;
        public int ToplamKayit { get; set; }
        public List<AsiKaydiDto> Asilar { get; set; } = new();
    }

    public class DurumSayisiDto
    {
        public string Durum { get; set; } = string.Empty;
        public int Adet { get; set; }
    }

    public class VeterinerYogunlukDto
    {
        public string Veteriner { get; set; } = string.Empty;
        public int RandevuSayisi { get; set; }
    }

    public class IstatistikYanitDto
    {
        public int ToplamKlinik { get; set; }
        public int ToplamVeteriner { get; set; }
        public int ToplamHizmet { get; set; }
        public int ToplamEvcilHayvan { get; set; }
        public int ToplamRandevu { get; set; }
        public decimal OnayliVeTamamlananGelir { get; set; }
        public List<DurumSayisiDto> DurumDagilimi { get; set; } = new();
        public List<VeterinerYogunlukDto> EnYogunVeterinerler { get; set; } = new();
    }

    public class RandevuOlusturIstekDto
    {
        public int EvcilHayvanId { get; set; }
        public int VeterinerId { get; set; }
        public int HizmetId { get; set; }
        public DateTime RandevuTarihi { get; set; }
        public string? Notlar { get; set; }
    }

    public class RandevuSonucDto
    {
        public bool Basarili { get; set; }
        public string Mesaj { get; set; } = string.Empty;
        public int? RandevuId { get; set; }
        public string? EvcilHayvanAdi { get; set; }
        public string? VeterinerAdi { get; set; }
        public string? HizmetAdi { get; set; }
        public string? RandevuTarihi { get; set; }
        public string? Durum { get; set; }
    }
}
using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models
{
    public class Randevu
    {
        public int Id { get; set; }

        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }

        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        public int HizmetId { get; set; }
        public Hizmet? Hizmet { get; set; }

        public DateTime RandevuTarihi { get; set; }

        [Required, MaxLength(50)]
        public string Durum { get; set; } = "Beklemede";

        [MaxLength(500)]
        public string? Notlar { get; set; }
        [MaxLength(1000)]
        public string? MuayeneNotu { get; set; }
    }
}
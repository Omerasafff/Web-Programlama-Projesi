using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikSistemi.Models
{
    public class Veteriner
    {
        public int Id { get; set; }

        [Required, MaxLength(150)]
        public string AdSoyad { get; set; } = string.Empty;

        [Required, MaxLength(150)]
        public string UzmanlikAlani { get; set; } = string.Empty;

        [MaxLength(11)]
        public string? Telefon { get; set; }

        [Required, EmailAddress, MaxLength(150)]
        public string Eposta { get; set; } = string.Empty;

        public int KlinikId { get; set; }
        public Klinik? Klinik { get; set; }
        public ICollection<VeterinerHizmet> VeterinerHizmetler { get; set; } = new List<VeterinerHizmet>();
      public ICollection<VeterinerMusaitlik> Musaitlikler
        { get; set; } = new List<VeterinerMusaitlik>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}
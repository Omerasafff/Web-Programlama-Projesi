
using System.ComponentModel.DataAnnotations;
namespace VeterinerKlinikSistemi.Models
{
    public class AsiKaydi
    {
        public int Id { get; set; }
        
        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }
        [Required,MaxLength(100)]
        public string AsiAdi { get; set; }=string.Empty;
        public DateTime UygulamaTarihi { get; set; }
        public DateTime? SonrakiTarih { get; set; }
        [MaxLength(500)]
        public string? Notlar {  get; set; }
    }
}

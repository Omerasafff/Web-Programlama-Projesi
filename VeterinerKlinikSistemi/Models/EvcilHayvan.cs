using System.ComponentModel.DataAnnotations;
namespace VeterinerKlinikSistemi.Models
{
    public class EvcilHayvan
    {
        public int Id { get; set; }
        [Required,MaxLength(150)]
        public string Ad {  get; set; }=string.Empty;
        [Range(0, 40, ErrorMessage = "Yaş 0 ile 40 arasında olmalıdır.")]
        public int Yas { get; set; }
        [Required, MaxLength(150)]
        public string Tur { get; set; } = string.Empty;
        [Required, MaxLength(150)]
        public string Irk { get; set; } = string.Empty;
        
        public DateTime? DogumTarihi { get; set; } //dogum tarıhı bılınmıyo olabılır
        [Range(0.1,200) ]
        public double Kilo { get; set; }
        [Required]
        public string SahipId { get; set; }= string.Empty;
        //bir hayvanın bır sahıbı bır sahıbın bırden cok evcıl hayvanı olabılır 1 n ılıskısı
        public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();



    }
}

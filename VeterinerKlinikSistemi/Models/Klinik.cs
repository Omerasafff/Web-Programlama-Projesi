using System.ComponentModel.DataAnnotations;
namespace VeterinerKlinikSistemi.Models
{
    public class Klinik
    {
        public int Id { get; set; }

        [Required, MaxLength(150)]
        public string Ad { get; set; } = string.Empty;

        [Required, MaxLength(300)]
        public string Adres { get; set; } = string.Empty;

        [MaxLength(20)]
        public string? Telefon { get; set; }

        public TimeSpan AcilisSaati { get; set; } = new TimeSpan(9, 0, 0);
        public TimeSpan KapanisSaati { get; set; } = new TimeSpan(18, 30, 0);

        // Bir klinikte birden fazla veteriner çalışabilir (1-N)
        public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
    }
}

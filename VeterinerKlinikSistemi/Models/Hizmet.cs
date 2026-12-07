using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace VeterinerKlinikSistemi.Models
{
    public class Hizmet
    {
     public int Id { get; set; }
        [Required,MaxLength(150)]
        public string Ad {  get; set; }=string.Empty;
        [ MaxLength(500)]
        public string? Aciklama {  get; set; }
        [Column(TypeName = "decimal(10,2)]")]
        public decimal Ucret {  get; set; }
        [Range(5,400)]
        public int SüreDakika { get; set; }
        public ICollection<VeterinerHizmet> VeterinerHizmetler
        { get; set; } = new List<VeterinerHizmet>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();







    }

}

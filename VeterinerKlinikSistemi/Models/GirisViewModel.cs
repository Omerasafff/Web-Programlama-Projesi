
using System.ComponentModel.DataAnnotations;
namespace VeterinerKlinikSistemi.Models
{
    public class GirisViewModel
    {
        [Required(ErrorMessage = "E-posta adresi zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
        public string Eposta { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre zorunludur.")]
        [DataType(DataType.Password)]
        public string Sifre { get; set; } = string.Empty;
        public bool BeniHatirla { get; set; } 
    }
}

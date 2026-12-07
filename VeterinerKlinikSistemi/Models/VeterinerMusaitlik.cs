namespace VeterinerKlinikSistemi.Models
{
    public class VeterinerMusaitlik
    {
        public int Id { get; set; }
        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }
        public DayOfWeek Gun { get; set; }
        public TimeSpan BaslangicSaati { get; set; }= new TimeSpan(9, 0, 0);    
        public TimeSpan BitisSaati { get; set; }= new TimeSpan(18, 30, 0);
       
    }
}

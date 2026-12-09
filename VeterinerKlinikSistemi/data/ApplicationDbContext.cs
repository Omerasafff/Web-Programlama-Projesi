using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Klinik> Klinikler { get; set; }
        public DbSet<Veteriner> Veterinerler { get; set; }
        public DbSet<Hizmet> Hizmetler { get; set; }
        public DbSet<VeterinerHizmet> VeterinerHizmetler { get; set; }
        public DbSet<VeterinerMusaitlik> VeterinerMusaitlikler { get; set; }
        public DbSet<EvcilHayvan> EvcilHayvanlar { get; set; }
        public DbSet<AsiKaydi> AsiKayitlari { get; set; }
        public DbSet<Randevu> Randevular { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // VeterinerHizmet ara tablosunun kendi Id'si yok;
            // VeterinerId + HizmetId ikilisini birleşik anahtar (Composite Key) yapıyoruz.
            modelBuilder.Entity<VeterinerHizmet>()
                .HasKey(vh => new { vh.VeterinerId, vh.HizmetId });
        }
    }
}
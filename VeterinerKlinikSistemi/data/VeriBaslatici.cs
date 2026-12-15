using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Data
{
    public static class VeriBaslatici
    {
        public static async Task BaslatAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

            await context.Database.MigrateAsync();

            // 1. Üç temel rolü oluştur: Admin, Veteriner, Uye
            string[] roller = { "Admin", "Veteriner", "Uye" };
            foreach (var rol in roller)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                {
                    await roleManager.CreateAsync(new IdentityRole(rol));
                }
            }

            // 2. Zorunlu Admin hesabı: b241210096@sakarya.edu.tr / Şifre: sau
            string adminEmail = "b241210096@sakarya.edu.tr";
            var adminUser = await userManager.FindByEmailAsync(adminEmail);
            if (adminUser == null)
            {
                adminUser = new IdentityUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true
                };
                var sonuc = await userManager.CreateAsync(adminUser, "sau");
                if (sonuc.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
            }
            else if (!await userManager.IsInRoleAsync(adminUser, "Admin"))
            {
                await userManager.AddToRoleAsync(adminUser, "Admin");
            }

            // 3. Klinik yoksa örnek klinik oluştur, varsa ilk kliniği al
            var klinik = await context.Klinikler.FirstOrDefaultAsync();
            if (klinik == null)
            {
                klinik = new Klinik
                {
                    Ad = "Sakarya Merkez Veteriner Kliniği",
                    Adres = "Serdivan / Sakarya",
                    Telefon = "02641234567",
                    AcilisSaati = new TimeSpan(9, 0, 0),
                    KapanisSaati = new TimeSpan(19, 0, 0)
                };
                context.Klinikler.Add(klinik);
                await context.SaveChangesAsync();
            }

            // 4. Hizmet yoksa örnek hizmetleri oluştur
            if (!await context.Hizmetler.AnyAsync())
            {
                context.Hizmetler.AddRange(
                    new Hizmet { Ad = "Genel Muayene", Aciklama = "Detaylı fiziksel kontrol", SüreDakika = 30, Ucret = 500 },
                    new Hizmet { Ad = "Karma Aşı Uygulaması", Aciklama = "Yıllık koruyucu aşı", SüreDakika = 30, Ucret = 750 }
                );
                await context.SaveChangesAsync();
            }

            // 5. Örnek Veteriner kaydı ve Veteriner kullanıcı hesabı
            string vetEmail = "veteriner@sakarya.edu.tr";
            var vet = await context.Veterinerler.FirstOrDefaultAsync(v => v.Eposta == vetEmail);
            if (vet == null)
            {
                vet = new Veteriner
                {
                    AdSoyad = "Dr. Ahmet Yılmaz",
                    UzmanlikAlani = "Küçük Hayvan & Dahiliye",
                    Telefon = "05551112233",
                    Eposta = vetEmail,
                    KlinikId = klinik.Id
                };
                context.Veterinerler.Add(vet);
                await context.SaveChangesAsync();

                var tumHizmetler = await context.Hizmetler.ToListAsync();
                foreach (var h in tumHizmetler)
                {
                    context.VeterinerHizmetler.Add(new VeterinerHizmet
                    {
                        VeterinerId = vet.Id,
                        HizmetId = h.Id
                    });
                }

                for (int gun = 1; gun <= 5; gun++)
                {
                    context.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
                    {
                        VeterinerId = vet.Id,
                        Gun = (DayOfWeek)gun,
                        BaslangicSaati = new TimeSpan(9, 0, 0),
                        BitisSaati = new TimeSpan(18, 0, 0)
                    });
                }
                await context.SaveChangesAsync();
            }

            var vetUser = await userManager.FindByEmailAsync(vetEmail);
            if (vetUser == null)
            {
                vetUser = new IdentityUser
                {
                    UserName = vetEmail,
                    Email = vetEmail,
                    EmailConfirmed = true
                };
                var sonuc = await userManager.CreateAsync(vetUser, "sau");
                if (sonuc.Succeeded)
                {
                    await userManager.AddToRoleAsync(vetUser, "Veteriner");
                }
            }
            else if (!await userManager.IsInRoleAsync(vetUser, "Veteriner"))
            {
                await userManager.AddToRoleAsync(vetUser, "Veteriner");
            }
        }
    }
}
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinikSistemi.Data
{
    public static class VeriBaslatici
    {
        public static async Task BaslatAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

            // 1. Roller yoksa oluştur
            string[] roller = { "Admin", "Uye" };
            foreach (var rol in roller)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                {
                    await roleManager.CreateAsync(new IdentityRole(rol));
                }
            }

            // 2. Varsayılan Admin kullanıcısı yoksa oluştur
            string adminEmail = "admin@veteriner.com";
            var adminKullanici = await userManager.FindByEmailAsync(adminEmail);

            if (adminKullanici == null)
            {
                var yeniAdmin = new IdentityUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true
                };

                var sonuc = await userManager.CreateAsync(yeniAdmin, "123456");
                if (sonuc.Succeeded)
                {
                    await userManager.AddToRoleAsync(yeniAdmin, "Admin");
                }
            }
        }
    }
}
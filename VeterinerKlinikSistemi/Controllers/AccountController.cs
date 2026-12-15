using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;

        public AccountController(UserManager<IdentityUser> userManager, SignInManager<IdentityUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        // GİRİŞ SAYFASI 
        [HttpGet]
        public IActionResult Giris() => View();

        // GİRİŞ İŞLEMİ 
        [HttpPost]
        public async Task<IActionResult> Giris(GirisViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var sonuc = await _signInManager.PasswordSignInAsync(
                model.Eposta, model.Sifre, model.BeniHatirla, lockoutOnFailure: false);

            if (sonuc.Succeeded)
            {
                return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError("", "E-posta veya şifre hatalı.");
            return View(model);
        }

        // KAYIT SAYFASI 
        [HttpGet]
        public IActionResult Kayit() => View();

        // KAYIT İŞLEMİ 
        [HttpPost]
        public async Task<IActionResult> Kayit(KayitViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var yeniKullanici = new IdentityUser
            {
                UserName = model.Eposta,
                Email = model.Eposta
            };

            var sonuc = await _userManager.CreateAsync(yeniKullanici, model.Sifre);

            if (sonuc.Succeeded)
            {
                // Yeni kayıt olan herkese otomatik "Uye" rolü veriyoruz
                await _userManager.AddToRoleAsync(yeniKullanici, "Uye");
                await _signInManager.SignInAsync(yeniKullanici, isPersistent: false);
                return RedirectToAction("Index", "Home");
            }

            foreach (var hata in sonuc.Errors)
            {
                ModelState.AddModelError("", hata.Description);
            }
            return View(model);
        }
        // ÜYE OL SAYFASI (GET: /Account/KayitOl)
        [HttpGet]
        public IActionResult KayitOl()
        {
            return View();
        }

        // ÜYE OL İŞLEMİ (POST: /Account/KayitOl)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KayitOl(string email, string password, string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("", "E-posta ve şifre alanları zorunludur.");
                return View();
            }

            if (password != confirmPassword)
            {
                ModelState.AddModelError("", "Şifreler birbiriyle uyuşmuyor.");
                return View();
            }

            var user = new IdentityUser
            {
                UserName = email.Trim(),
                Email = email.Trim(),
                EmailConfirmed = true
            };

            var sonuc = await _userManager.CreateAsync(user, password);
            if (sonuc.Succeeded)
            {
                // Yeni kayıt olan her kullanıcıya otomatik "Uye" rolü ata
                await _userManager.AddToRoleAsync(user, "Uye");
                await _signInManager.SignInAsync(user, isPersistent: false);
                return RedirectToAction("Index", "Home");
            }

            foreach (var hata in sonuc.Errors)
            {
                ModelState.AddModelError("", hata.Description);
            }

            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cikis()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }


    }
}
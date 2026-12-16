using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace VeterinerKlinikSistemi.Security
{
    public class McpKimlikDogrulamaHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        private readonly IConfiguration _configuration;
        private readonly UserManager<IdentityUser> _userManager;

        public McpKimlikDogrulamaHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            IConfiguration configuration,
            UserManager<IdentityUser> userManager)
            : base(options, logger, encoder)
        {
            _configuration = configuration;
            _userManager = userManager;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            string? beklenenAnahtar = _configuration["McpAyarlari:ApiKey"];
            if (string.IsNullOrWhiteSpace(beklenenAnahtar))
            {
                Logger.LogWarning("MCP AUTH HATASI: secrets.json icinde McpAyarlari:ApiKey bos veya okunamadi.");
                return AuthenticateResult.Fail("Sunucu tarafında MCP API anahtarı yapılandırılmamış.");
            }

            string? gelenAnahtar = null;

            if (Request.Headers.TryGetValue("Authorization", out var authHeader))
            {
                var deger = authHeader.ToString();
                if (deger.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    gelenAnahtar = deger["Bearer ".Length..].Trim();
                }
            }

            if (string.IsNullOrEmpty(gelenAnahtar) && Request.Headers.TryGetValue("X-Mcp-Key", out var mcpHeader))
            {
                gelenAnahtar = mcpHeader.ToString().Trim();
            }

            if (string.IsNullOrEmpty(gelenAnahtar) && Request.Query.TryGetValue("apiKey", out var queryKey))
            {
                gelenAnahtar = queryKey.ToString().Trim();
            }

            if (string.IsNullOrEmpty(gelenAnahtar) || gelenAnahtar != beklenenAnahtar)
            {
                Logger.LogWarning("MCP AUTH HATASI: Gelen anahtar eksik veya eslesmedi. Gelen: '{Gelen}'", gelenAnahtar ?? "YOK");
                return AuthenticateResult.Fail("Geçersiz veya eksik MCP erişim anahtarı.");
            }

            string? hedefEposta = Request.Headers.TryGetValue("X-Kullanici-Eposta", out var epostaHeader)
                ? epostaHeader.ToString().Trim()
                : _configuration["McpAyarlari:VarsayilanKullaniciEposta"];

            if (string.IsNullOrWhiteSpace(hedefEposta))
            {
                Logger.LogWarning("MCP AUTH HATASI: secrets.json icinde VarsayilanKullaniciEposta bos.");
                return AuthenticateResult.Fail("MCP kullanıcısı belirlenemedi.");
            }

            var user = await _userManager.FindByEmailAsync(hedefEposta);
            if (user == null)
            {
                Logger.LogWarning("MCP AUTH HATASI: '{Eposta}' e-postasi veritabaninda (AspNetUsers) bulunamadi.", hedefEposta);
                return AuthenticateResult.Fail($"'{hedefEposta}' e-posta adresine sahip kullanıcı bulunamadı.");
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id),
                new(ClaimTypes.Name, user.UserName ?? hedefEposta),
                new(ClaimTypes.Email, user.Email ?? hedefEposta)
            };

            var roller = await _userManager.GetRolesAsync(user);
            foreach (var rol in roller)
            {
                claims.Add(new Claim(ClaimTypes.Role, rol));
            }

            var identity = new ClaimsIdentity(claims, Scheme.Name);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, Scheme.Name);

            return AuthenticateResult.Success(ticket);
        }
    }
}
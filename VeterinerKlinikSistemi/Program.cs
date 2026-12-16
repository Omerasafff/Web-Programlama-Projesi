using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Mcp;
using VeterinerKlinikSistemi.Security;
using VeterinerKlinikSistemi.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = false;
    options.Password.RequiredLength = 3;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Giris";
});

// MVC, REST API ve MCP sunucusunun ortak kullanacağı servis katmanı
builder.Services.AddScoped<IKlinikServisi, KlinikServisi>();

// MCP ucu için API anahtarı tabanlı kimlik doğrulama şeması
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpKimlikDogrulamaHandler>("McpKeyScheme", null);

// MCP Inspector tarayıcı bağlantıları için CORS izni
builder.Services.AddCors(options =>
{
    options.AddPolicy("McpCorsPolicy", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader()
              .WithExposedHeaders("Mcp-Session-Id");
    });
});

// MCP Sunucusu ve araçlarının kaydı
builder.Services
    .AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}



app.UseRouting();
app.UseCors("McpCorsPolicy");
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapControllers();

// Yetkilendirme korumalı MCP ucu
app.MapMcp("/mcp").RequireAuthorization(policy =>
{
    policy.AddAuthenticationSchemes("McpKeyScheme");
    policy.RequireAuthenticatedUser();
});

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

await VeriBaslatici.BaslatAsync(app.Services);

app.Run();
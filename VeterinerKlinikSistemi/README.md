# PatiCare Vet — Veteriner Klinik Yönetim ve MCP Randevu Sistemi

**Öğrenci:** Ömer Asaf Aşkın  
**Öğrenci No:** B241210096  
**Bölüm:** Sakarya Üniversitesi — Bilgisayar Mühendisliği Bölümü  
**Ders:** Web Programlama (2026)

---

## 1. Proje Özeti

**PatiCare Vet (`VeterinerKlinikSistemi`)**, veteriner kliniklerinin şube, hizmet, veteriner hekim, çalışma saati, evcil hayvan, aşı takvimi ve randevu süreçlerini tek merkezden yöneten **ASP.NET Core MVC** tabanlı web uygulamasıdır. Sistem ayrıca **Model Context Protocol (MCP)** sunucusu barındırarak yapay zekâ istemcilerinin kimlik doğrulamalı biçimde uygun randevu saatlerini sorgulamasına, aşı takvimine erişmesine ve randevu oluşturmasına olanak tanır.

---

## 2. Kullanılan Teknolojiler ve Mimari

- **Backend:** ASP.NET Core MVC (.NET), C#
- **Veritabanı & ORM:** PostgreSQL, Entity Framework Core (Code-First Migrations)
- **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity (`Admin`, `Veteriner` ve Standart Üye rolleri)
- **Yapay Zekâ Entegrasyonu:** Model Context Protocol (MCP) — Streamable HTTP (`/mcp`)
- **Önyüz (Frontend):** Bootstrap 5, Bootstrap Icons, Plus Jakarta Sans (Google Fonts), özel kurumsal CSS (`site.css`)

---

## 3. Veritabanı Yapısı ve Temel Modüller

- **Klinikler (`Klinikler`):** Şube adı, adres, telefon ve iletişim bilgileri yönetimi.
- **Hizmetler (`Hizmetler`):** Genel muayene, aşılama, cerrahi ve bakım hizmetlerinin süre ve ücret tanımları.
- **Veterinerler (`Veterinerler`):** Hekim bilgileri, bağlı bulundukları klinik ve verdikleri hizmet eşleştirmeleri.
- **Evcil Hayvanlar (`EvcilHayvanlar`):** Üyelerin kendilerine ait evcil dostlarının tür, ırk, yaş ve kimlik kayıtları.
- **Aşı Kayıtları (`AsiKayitlari`):** Hayvan bazlı uygulanan ve planlanan aşıların tarih ve detay takibi.
- **Randevular (`Randevular`):** Veteriner çalışma saatlerine ve çakışma kurallarına bağlı randevu oluşturma, onaylama (`VeterinerPanel`) ve yönetim (`Randevular/Yonetim`) süreçleri.

---

## 4. Rol Bazlı Yetkilendirme Akışı

| Rol | Erişim ve Yetki Kapsamı |
| :--- | :--- |
| **Ziyaretçi** | Ana sayfa, kliniklerimiz ve veteriner hekim kadrosunu görüntüleme, kayıt olma ve giriş yapma. |
| **Üye (Hayvan Sahibi)** | Kendi evcil hayvanlarını ekleme/düzenleme, aşı kayıtlarını inceleme, uygun saatlere göre randevu alma ve mevcut randevularını takip etme. |
| **Veteriner** | `VeterinerPanel` üzerinden kendisine atanan randevuları görüntüleme, onaylama/tamamlama ve muayene/aşı süreçlerini yönetme. |
| **Admin** | `Yönetim Paneli` üzerinden klinik, hizmet, veteriner tanımları ile tüm sistem genelindeki randevuları yönetme. |

---

## 5. MCP (Model Context Protocol) Sunucu Entegrasyonu

Uygulama `/mcp` uç noktası üzerinden **Streamable HTTP** protokolü ile dış MCP istemcilerine (MCP Inspector, Claude Desktop vb.) hizmet verir.

### Güvenlik ve Kimlik Doğrulama (`McpKimlikDogrulamaHandler`)
- İstemcilerden gelen istekler `Authorization: Bearer <ApiKey>`, `X-Mcp-Key` başlığı veya `apiKey` sorgu parametresi üzerinden doğrulanır.
- Gizli anahtar ve varsayılan kullanıcı eşleşmesi kaynak kod yerine `.NET User Secrets` (`secrets.json`) üzerinde tutulur.
- Doğrulanan anahtar, `UserManager<IdentityUser>` aracılığıyla veritabanındaki gerçek kullanıcı ve rolleriyle (`ClaimsPrincipal`) eşleştirilir; anahtarsız veya hatalı istekler **401 Unauthorized** ile reddedilir.

### Sunulan MCP Araçları (`Tools`)
1. **`uygun_saatler(hizmetId, tarih)`:** Belirtilen hizmet ve tarihte görevli veteriner hekimleri, çalışma aralıklarını ve mevcut randevularla çakışmayan boş saat dilimlerini (`BosSaatler`) listeler.
2. **`asi_takvimi(hayvanAdi)`:** Kimliği doğrulanmış üyeye ait evcil hayvanın sistemdeki `HayvanId` bilgisini ve geçmiş/planlı aşı kayıtlarını JSON formatında döndürür.
3. **`randevu_olustur(evcilHayvanId, veterinerId, hizmetId, randevuTarihi, notlar)`:** Kullanıcının kendi evcil hayvanı adına çalışma saati ve çakışma kontrollerini uygulayarak veritabanında `"Beklemede"` durumunda yeni randevu oluşturur.

---

## 6. Kurulum ve Çalıştırma

1. Depoyu klonlayın ve `VeterinerKlinikSistemi` dizinine geçin.
2. `appsettings.json` içindeki PostgreSQL bağlantı dizesini kendi yerel sunucunuza göre güncelleyin.
3. MCP gizli anahtarını tanımlayın:
   ```bash
   dotnet user-secrets set "McpAyarlari:ApiKey" "sau-vet-mcp-2026-gizli-anahtar"
   dotnet user-secrets set "McpAyarlari:VarsayilanKullaniciEposta" "kayitli-uye-eposta@ornek.com"
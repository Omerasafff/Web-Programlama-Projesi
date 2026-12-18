# PatiCare Vet — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** B241210096
- **Adı Soyadı:** Ömer Asaf Aşkın
- **Bölüm:** Sakarya Üniversitesi — Bilgisayar Mühendisliği Bölümü
- **Ders Grubu:** A Grubu
- **GitHub Bağlantısı:** https://github.com/Omerasafff/Web-Programlama-Projesi

---

## 1. Proje Tanıtımı

**PatiCare Vet (`VeterinerKlinikSistemi`)**, veteriner kliniklerinin şube, hizmet, veteriner hekim, çalışma saati, evcil hayvan, aşı takvimi ve randevu süreçlerini tek merkezden yöneten **ASP.NET Core MVC (.NET 10 LTS)** tabanlı bir web uygulamasıdır.

Sistem; rol bazlı yetkilendirme (`Admin`, `Veteriner`, `Uye`), LINQ tabanlı filtreleme ve DTO dönüşü sunan **REST API** katmanı ve yapay zekâ asistanlarının kimlik doğrulamalı biçimde randevu ve aşı bilgilerine erişmesini sağlayan **Model Context Protocol (MCP)** sunucusunu ortak servis katmanı (`IKlinikServisi`) üzerinde birleştirir.

---

## 2. Kullanılan Teknolojiler ve Mimari

- **Backend:** ASP.NET Core MVC (.NET 10 LTS), C#
- **Veritabanı & ORM:** PostgreSQL, Entity Framework Core (Code-First Migrations), LINQ
- **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity
- **Yapay Zekâ Entegrasyonu:** `ModelContextProtocol.AspNetCore` — Streamable HTTP (`/mcp`)
- **Önyüz (Frontend):** Bootstrap 5, Bootstrap Icons, Plus Jakarta Sans (Google Fonts), HTML5, CSS3, JavaScript, jQuery

---

## 3. Veritabanı Modeli (ER Diyagramı)

Sistem ilişkisel PostgreSQL veritabanı üzerinde çalışır. Hayvan sahipleri (`AspNetUsers`) birden fazla evcil hayvan tanımlayabilir; her hayvanın aşı kayıtları ve randevuları ilişkisel olarak tutulur. Veteriner hekimlerin verebildiği hizmetler `VeterinerHizmet` ara tablosuyla (bileşik anahtar), çalışma günleri ise `VeterinerMusaitlik` tablosuyla yönetilir.

<img width="847" height="891" alt="image" src="https://github.com/user-attachments/assets/fa6bc026-6921-489b-9b64-fec5e4dda09c" />

## 4. Rol Bazlı Yetkilendirme Akışı

| Rol | Erişim ve Yetki Kapsamı |
| :--- | :--- |
| **Ziyaretçi** | Ana sayfa, kliniklerimiz ve veteriner hekim kadrosunu filtreleyerek görüntüleme, kayıt olma ve giriş yapma. |
| **Üye (`Uye`)** | Yalnızca kendi evcil hayvanlarını ekleme/düzenleme/silme, aşı kayıtlarını ve yaklaşan/gecikmiş doz durumlarını takip etme, müsait saatlere göre randevu alma ve muayene notlarını görüntüleme. |
| **Veteriner (`Veteriner`)** | `VeterinerPanel` üzerinden yalnızca kendisine atanan randevuları görüntüleme, onaylama/reddetme ve tamamlanan muayeneler için muayene notu girme. |
| **Admin (`Admin`)** | `Yönetim Paneli` üzerinden klinik, hizmet, veteriner hekim, hekim müsaitlikleri ve tüm sistem genelindeki randevuları yönetme. |

---

## 5. REST API Uçları ve Örnek İstek / Cevap

REST API katmanı (`VeterinerApiController`) veritabanı varlıklarını doğrudan döndürmek yerine **DTO (Data Transfer Object)** nesneleri kullanır, LINQ sorguları ile filtreleme/gruplama yapar ve standart HTTP durum kodları (`200 OK`, `201 Created`, `400 Bad Request`, `401 Unauthorized`, `404 Not Found`) üretir.

### Sunulan Uçlar
- `GET /api/veterinerler?uzmanlik={uzmanlik}&klinikId={klinikId}` — Uzmanlık alanı ve kliniğe göre veteriner hekimleri ve verdikleri hizmetleri listeler.
- `GET /api/klinikler/{klinikId}/hizmetler` — Seçilen klinikte verilen hizmetleri ve ilgili hekimleri LINQ `GroupBy` ile gruplayarak döndürür.
- `GET /api/randevular/durum?tarih=2026-12-18&veterinerId=1&hizmetId=1` — Seçilen tarih, veteriner ve hizmet süresine göre çalışma saatlerini, dolu aralıkları ve boş saat dilimlerini getirir.
- `GET /api/evcil-hayvanlar/{hayvanId}/asilar` — Kimliği doğrulanmış kullanıcıya ait evcil hayvanın geçmiş ve yaklaşan aşı takvimini döndürür.
- `POST /api/randevular` — Kimliği doğrulanmış üye için çalışma saati ve çakışma kontrolü yaparak `"Beklemede"` durumunda yeni randevu oluşturur.
- `GET /api/istatistikler` — Sistemdeki klinik, veteriner, randevu durum dağılımı, en yoğun hekimler ve gelir özetini döndürür.

### Örnek İstek ve Cevap
**İstek:**
```http
GET /api/randevular/durum?tarih=2026-12-18&veterinerId=1&hizmetId=1 HTTP/1.1
Host: localhost:5058
Accept: application/json
```

**Cevap (`200 OK`):**
```json
{
  "tarih": "2026-12-18",
  "gun": "Friday",
  "veterinerDurumlari": [
    {
      "veterinerId": 1,
      "adSoyad": "Dr. Ahmet Yılmaz",
      "uzmanlikAlani": "Küçük Hayvan & Dahiliye",
      "klinikAdi": "Sakarya Merkez Veteriner Kliniği",
      "calisiyorMu": true,
      "calismaSaatleri": [
        "09:00 - 18:00"
      ],
      "doluSaatler": [],
      "bosSaatler": [
        "09:00",
        "09:30",
        "10:00",
        "10:30"
      ]
    }
  ]
}
```

---

## 6. MCP (Model Context Protocol) Sunucu Entegrasyonu

Uygulama `/mcp` uç noktası üzerinden **Streamable HTTP** protokolü ile dış MCP istemcilerine (MCP Inspector, Claude Desktop, VS Code vb.) hizmet verir. Tüm MCP araçları MVC sayfaları ve REST API ile aynı servis katmanını (`IKlinikServisi`) kullanır.

### Güvenlik ve Kimlik Doğrulama (`McpKimlikDogrulamaHandler`)
- İstemcilerden gelen istekler `Authorization: Bearer <ApiKey>`, `X-Mcp-Key` başlığı veya `apiKey` sorgu parametresi üzerinden doğrulanır.
- Gizli anahtar ve varsayılan kullanıcı eşleşmesi kaynak kod yerine `.NET User Secrets` (`secrets.json`) üzerinde tutulur.
- Doğrulanan anahtar, `UserManager<IdentityUser>` aracılığıyla veritabanındaki gerçek kullanıcı ve rolleriyle (`ClaimsPrincipal`) eşleştirilir; anahtarsız veya hatalı istekler **401 Unauthorized** ile reddedilir.

### Sunulan MCP Araçları (`KlinikMcpAraclari`)
1. **`uygun_saatler(hizmetId, tarih)`:** Belirtilen hizmet ve tarihte görevli veteriner hekimleri, çalışma aralıklarını ve mevcut randevularla çakışmayan boş saat dilimlerini (`BosSaatler`) listeler.
2. **`asi_takvimi(hayvanAdi)`:** Kimliği doğrulanmış üyeye ait evcil hayvanın sistemdeki `HayvanId` bilgisini ve geçmiş/yaklaşan aşı kayıtlarını JSON formatında döndürür.
3. **`randevu_olustur(evcilHayvanId, veterinerId, hizmetId, randevuTarihi, notlar)`:** Hizmet süresini ve mevcut randevuları kontrol ederek çakışma yoksa `"Beklemede"` durumunda yeni randevu oluşturur; çakışma veya mesai dışı saat varsa nedenini açıklayan mesaj döndürür.

---

## 7. Ekran Görüntüleri

### Web Uygulaması Arayüzü
![Ana Sayfa](screenshots/ana-sayfa.png)
![Aşı Kayıtları ve Randevular](screenshots/asi-ve-randevu.png)
![Yönetim ve Veteriner Paneli](screenshots/yonetim-paneli.png)

### MCP Inspector Araç Çağrıları
![MCP uygun_saatler Çıktısı](screenshots/mcp-uygun-saatler.png)
![MCP asi_takvimi Çıktısı](screenshots/mcp-asi-takvimi.png)
![MCP randevu_olustur Çıktısı](screenshots/mcp-randevu-olustur.png)

---

## 8. Kurulum ve Çalıştırma

1. Depoyu klonlayın ve `VeterinerKlinikSistemi` dizinine geçin.
2. PostgreSQL bağlantı dizesini ve MCP gizli anahtarını `.NET User Secrets` üzerinden tanımlayın:
   ```bash
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=VeterinerKlinikSistemi;Username=postgres;Password=SIFRENIZ"
   dotnet user-secrets set "McpAyarlari:ApiKey" "sau-vet-mcp-2026-gizli-anahtar"
   dotnet user-secrets set "McpAyarlari:VarsayilanKullaniciEposta" "kayitli-uye-eposta@ornek.com"
   ```
3. Veritabanı tablolarını oluşturun ve uygulamayı başlatın:
   ```bash
   dotnet ef database update
   dotnet run
   ```
4. Varsayılan hesap bilgileri (`VeriBaslatici`):
   - **Admin:** `b241210096@sakarya.edu.tr` / Şifre: `sau`
   - **Örnek Veteriner:** `veteriner@sakarya.edu.tr` / Şifre: `sau`
5. MCP araçlarını test etmek için `npx @modelcontextprotocol/inspector` komutunu çalıştırıp `http://localhost:5058/mcp?apiKey=sau-vet-mcp-2026-gizli-anahtar` adresine bağlanın.

# PatiCare Vet — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** B241210096
- **Adı Soyadı:** Ömer Asaf Aşkın
- **Bölüm:** Sakarya Üniversitesi — Bilgisayar Mühendisliği Bölümü
- **Ders Grubu:** [DERS GRUBUNU YAZ]
- **GitHub Bağlantısı:** https://github.com/KULLANICI_ADIN/Web-Programlama-Projesi

---

## 1. Proje Tanıtımı

**PatiCare Vet (`VeterinerKlinikSistemi`)**, veteriner kliniklerinin şube, hizmet, veteriner hekim, çalışma saati, evcil hayvan, aşı takvimi ve randevu süreçlerini tek merkezden yöneten **ASP.NET Core MVC (.NET 10 LTS)** tabanlı bir web uygulamasıdır.

Sistem; rol bazlı yetkilendirme (`Admin`, `Veteriner`, `Üye`), LINQ tabanlı filtreleme sunan **REST API** katmanı ve yapay zekâ asistanlarının kimlik doğrulamalı biçimde randevu ve aşı bilgilerine erişmesini sağlayan **Model Context Protocol (MCP)** sunucusunu bir arada barındırır.

---

## 2. Kullanılan Teknolojiler ve Mimari

- **Backend:** ASP.NET Core MVC (.NET 10 LTS), C#
- **Veritabanı & ORM:** PostgreSQL, Entity Framework Core (Code-First Migrations), LINQ
- **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity
- **Yapay Zekâ Entegrasyonu:** `ModelContextProtocol.AspNetCore` — Streamable HTTP (`/mcp`)
- **Önyüz (Frontend):** Bootstrap 5, Bootstrap Icons, Plus Jakarta Sans (Google Fonts), HTML5, CSS3, JavaScript, jQuery

---

## 3. Veritabanı Modeli (ER Diyagramı)

Sistem ilişkisel PostgreSQL veritabanı üzerinde çalışır. Kullanıcılar (`AspNetUsers`) rollerine göre ayrılır; hayvan sahipleri birden fazla evcil hayvan tanımlayabilir ve her hayvanın aşı kayıtları ile randevuları ilişkisel olarak tutulur.

```mermaid
erDiagram
    ASP_NET_USERS ||--o{ EVCIL_HAYVANLAR : "sahip olur"
    ASP_NET_USERS ||--o| VETERINERLER : "hesap eslesmesi"
    KLINIKLER ||--o{ VETERINERLER : "calisir"
    KLINIKLER ||--o{ HIZMETLER : "sunar"
    VETERINERLER ||--o{ VETERINER_HIZMETLER : "verebilir"
    HIZMETLER ||--o{ VETERINER_HIZMETLER : "kapsar"
    VETERINERLER ||--o{ CALISMA_SAATLERI : "musaitlik"
    EVCIL_HAYVANLAR ||--o{ ASI_KAYITLARI : "sahiptir"
    EVCIL_HAYVANLAR ||--o{ RANDEVULAR : "icin alinir"
    VETERINERLER ||--o{ RANDEVULAR : "bakar"
    HIZMETLER ||--o{ RANDEVULAR : "secilir"

    KLINIKLER {
        int Id PK
        string Ad
        string Adres
        string Telefon
        string CalismaSaatleri
    }
    VETERINERLER {
        int Id PK
        string AdSoyad
        string UzmanlikAlani
        int KlinikId FK
        string UserId FK
    }
    HIZMETLER {
        int Id PK
        string Ad
        int SureDakika
        decimal Ucret
        int KlinikId FK
    }
    EVCIL_HAYVANLAR {
        int Id PK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
        string FotografYolu
        string SahipId FK
    }
    ASI_KAYITLARI {
        int Id PK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi
        int EvcilHayvanId FK
    }
    RANDEVULAR {
        int Id PK
        datetime RandevuTarihi
        string Durum
        string MuayeneNotu
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
    }
```

---

## 4. Rol Bazlı Yetkilendirme Akışı

| Rol | Erişim ve Yetki Kapsamı |
| :--- | :--- |
| **Ziyaretçi** | Ana sayfa, kliniklerimiz ve veteriner hekim kadrosunu görüntüleme, kayıt olma ve giriş yapma. |
| **Üye (Hayvan Sahibi)** | Yalnızca kendi evcil hayvanlarını ekleme/düzenleme, aşı kayıtlarını inceleme, uygun saatlere göre randevu alma ve mevcut randevularını takip etme. |
| **Veteriner** | `VeterinerPanel` üzerinden kendisine atanan randevuları görüntüleme, onaylama/reddetme ve tamamlanan muayeneler için not girme. |
| **Admin** | `Yönetim Paneli` üzerinden klinik, hizmet, veteriner tanımları ile tüm sistem genelindeki randevuları yönetme. |

---

## 5. REST API Uçları ve Örnek İstek / Cevap

REST API katmanı veritabanı varlıklarını doğrudan döndürmek yerine **DTO (Data Transfer Object)** nesneleri kullanır, LINQ sorguları ile filtreleme yapar ve standart HTTP durum kodları (`200 OK`, `400 Bad Request`, `404 Not Found`) üretir.

### Temel Uçlar
- `GET /api/VeterinerApi` — Tüm veteriner hekimleri uzmanlık ve klinik bilgileriyle listeler.
- `GET /api/RandevuApi/uygun-saatler?hizmetId=1&tarih=2026-12-18` — Seçilen hizmet ve tarihte müsait olan hekimleri ve boş saat dilimlerini getirir.
- `GET /api/AsiApi/hayvan/{hayvanId}` — İlgili evcil hayvanın geçmiş ve yaklaşan aşı kayıtlarını DTO formatında döndürür.

### Örnek İstek ve Cevap
**İstek:**
```http
GET /api/RandevuApi/uygun-saatler?hizmetId=1&tarih=2026-12-18 HTTP/1.1
Host: localhost:5058
Accept: application/json
```

**Cevap (`200 OK`):**
```json
[
  {
    "veterinerId": 1,
    "adSoyad": "Dr. Ahmet Yılmaz",
    "uzmanlikAlani": "Küçük Hayvan Hekimliği",
    "bosSaatler": [
      "09:00",
      "09:30",
      "10:30",
      "14:00"
    ]
  }
]
```

---

## 6. MCP (Model Context Protocol) Sunucu Entegrasyonu

Uygulama `/mcp` uç noktası üzerinden **Streamable HTTP** protokolü ile dış MCP istemcilerine (MCP Inspector, Claude Desktop vb.) hizmet verir. Tüm MCP araçları MVC ve REST API ile aynı servis katmanını kullanır.

### Güvenlik ve Kimlik Doğrulama (`McpKimlikDogrulamaHandler`)
- İstemcilerden gelen istekler `Authorization: Bearer <ApiKey>`, `X-Mcp-Key` başlığı veya `apiKey` sorgu parametresi üzerinden doğrulanır.
- Gizli anahtar ve varsayılan kullanıcı eşleşmesi kaynak kod yerine `.NET User Secrets` (`secrets.json`) üzerinde tutulur.
- Doğrulanan anahtar, `UserManager<IdentityUser>` aracılığıyla veritabanındaki gerçek kullanıcı ve rolleriyle (`ClaimsPrincipal`) eşleştirilir; anahtarsız veya hatalı istekler **401 Unauthorized** ile reddedilir.

### Sunulan MCP Araçları (`Tools`)
1. **`uygun_saatler(hizmetId, tarih)`:** Belirtilen hizmet ve tarihte görevli veteriner hekimleri, çalışma aralıklarını ve mevcut randevularla çakışmayan boş saat dilimlerini (`BosSaatler`) listeler.
2. **`asi_takvimi(hayvanAdi)`:** Kimliği doğrulanmış üyeye ait evcil hayvanın sistemdeki `HayvanId` bilgisini ve geçmiş/planlı aşı kayıtlarını JSON formatında döndürür.
3. **`randevu_olustur(evcilHayvanId, veterinerId, hizmetId, randevuTarihi, notlar)`:** Hizmet süresini ve mevcut randevuları kontrol ederek çakışma yoksa `"Beklemede"` durumunda yeni randevu oluşturur; çakışma varsa nedenini açıklayan mesaj döndürür.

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
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=VeterinerKlinikDb;Username=postgres;Password=SIFRENIZ"
   dotnet user-secrets set "McpAyarlari:ApiKey" "sau-vet-mcp-2026-gizli-anahtar"
   dotnet user-secrets set "McpAyarlari:VarsayilanKullaniciEposta" "kayitli-uye-eposta@ornek.com"
   ```
3. Veritabanı tablolarını oluşturun ve uygulamayı başlatın:
   ```bash
   dotnet ef database update
   dotnet run
   ```
4. MCP araçlarını test etmek için `npx @modelcontextprotocol/inspector` komutunu çalıştırıp `http://localhost:5058/mcp?apiKey=sau-vet-mcp-2026-gizli-anahtar` adresine bağlanın.

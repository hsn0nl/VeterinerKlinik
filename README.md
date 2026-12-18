# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Proje Başlığı:** PatiKlinik — Veteriner Kliniği Randevu ve Hasta Takip Sistemi
- **Öğrenci Numarası, Adı Soyadı:** `b231210011` — Hasan Önal
- **Ders Grubu:** `1.B`
- **GitHub Bağlantısı:** https://github.com/hsn0nl/VeterinerKlinik

---

## 1. Proje Hakkında

PatiKlinik, **ASP.NET Core MVC (.NET 10 LTS)** ve **PostgreSQL** kullanılarak geliştirilmiş bir veteriner kliniği randevu ve hasta takip uygulamasıdır. Sistemde klinikler ve çalışma saatleri, sunulan hizmetler (süre ve ücret bilgileriyle), veteriner hekimlerin uzmanlık alanları ve müsaitlik saatleri, hayvan sahiplerinin evcil hayvan kayıtları, aşı geçmişleri, randevu talepleri ve muayene notları yönetilir.

Projede iş kurallarının tekrarını önlemek için tüm çekirdek doğrulamalar ortak bir **servis katmanında** (`Services/`) yazılmıştır. Hem MVC denetleyicileri hem REST API uçları hem de **MCP (Model Context Protocol)** sunucusu aynı servis arayüzlerini kullanır.

### Roller ve Yetkilendirme
- **Admin (`b231210011@sakarya.edu.tr` / `sau`):** Klinik, çalışma saati, hizmet, uzmanlık alanı ve veteriner hekim tanımlamalarını yapar; tüm randevuları, hayvan kayıtlarını, aşıları ve hizmet bazlı ciro raporunu yönetir.
- **Veteriner (`Veteriner` rolü):** Yalnızca kendisine gelen randevuları görüntüler, onaylar veya reddeder; muayene notu girerek randevuyu tamamlar ve kendi haftalık müsaitlik saatlerini düzenler.
- **Üye / Hayvan Sahibi (`Uye` rolü):** Sisteme kayıt olur; kendi evcil hayvanlarını (isteğe bağlı fotoğraf yüklemeli) ve aşı kayıtlarını yönetir, uygun saatlere randevu alır ve kişisel MCP erişim anahtarlarını oluşturur.

### Temel İş Kuralları
- **Randevu Çakışma Hesabı:** Yeni veya güncellenen bir randevuda `[Başlangıç, Başlangıç + Hizmet.DurationMinutes]` aralığı kliniğin o günkü açık saatleri ve hekimin müsaitlik aralığı içinde olmalıdır. Hekimin iptal edilmemiş diğer randevularıyla `yeniBaslangic < mevcutBitis && yeniBitis > mevcutBaslangic` kesişimi varsa işlem `409 Conflict` ile reddedilir ve kullanıcıya hangi saat aralığıyla çakıştığı bildirilir.
- **Nesne Düzeyinde Yetkilendirme (IDOR Koruması):** Her üye yalnızca kendi `OwnerId` değerine bağlı evcil hayvan, aşı ve randevu kayıtlarına erişebilir. Adres çubuğunda veya API isteğinde `id` değiştirilerek başka bir üyenin verisine erişilmeye çalışıldığında `403 Forbidden` döndürülür.
- **Doğrulama:** Formlarda istemci tarafında jQuery Validation + `jquery.validate.unobtrusive`, sunucu tarafında DataAnnotations (`ModelState.IsValid`) ve servis katmanı kontrolleri birlikte çalışır.

---

## 2. Kullanılan Teknolojiler ve Kurulum

- ASP.NET Core MVC (.NET 10 LTS), C#
- PostgreSQL 17 & Entity Framework Core 10 (`Npgsql.EntityFrameworkCore.PostgreSQL`, Code First, Migration, LINQ)
- ASP.NET Core Identity
- `ModelContextProtocol.AspNetCore` (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

### Yerel Kurulum
`appsettings.json` dosyasında gerçek veritabanı parolası tutulmaz; bağlantı dizesi yerel `dotnet user-secrets` üzerinden okunur.

```bash
# 1. PostgreSQL bağlantı dizesini yerel user-secrets deposuna ekleyin
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=veteriner_klinik;Username=postgres;Password=PAROLANIZ" --project src/VeterinerKlinik.Web

# 2. Veritabanı tablolarını oluşturun
dotnet tool restore
dotnet tool run dotnet-ef database update --project src/VeterinerKlinik.Web

# 3. Uygulamayı başlatın (SeedData başlangıçta rolleri, admini ve örnek kayıtları ekler)
dotnet run --project src/VeterinerKlinik.Web
```

### Demo Hesapları
| Rol | E-posta | Şifre |
|---|---|---|
| Admin | `b231210011@sakarya.edu.tr` | `sau` |
| Veteriner | `vet.ayse@patidostu.local` | `Vet123!` |
| Üye 1 (Pamuk, Karabaş) | `uye@patidostu.local` | `Uye123!` |
| Üye 2 (Boncuk — IDOR testi) | `uye2@patidostu.local` | `Uye123!` |

---

## 3. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    ApplicationUser ||--o{ Pet : "sahibi"
    ApplicationUser ||--o| Veterinarian : "hekim profili"
    ApplicationUser ||--o{ McpApiToken : "MCP anahtari"

    Clinic ||--o{ ClinicWorkingHour : "calisma saatleri"
    Clinic ||--o{ Service : "hizmetler"
    Clinic ||--o{ Veterinarian : "gorev yeri"

    Veterinarian ||--o{ VeterinarianAvailability : "musaitlik"
    Veterinarian ||--o{ VeterinarianSpecialization : "uzmanlik"
    Specialization ||--o{ VeterinarianSpecialization : "uzmanlik alani"

    Veterinarian ||--o{ VeterinarianService : "verebildigi hizmet"
    Service ||--o{ VeterinarianService : "hizmet"

    Pet ||--o{ VaccinationRecord : "asi kayitlari"
    Veterinarian ||--o{ VaccinationRecord : "uygulayan hekim"

    Pet ||--o{ Appointment : "randevular"
    Veterinarian ||--o{ Appointment : "atanan hekim"
    Service ||--o{ Appointment : "secilen hizmet"

    ApplicationUser {
        string Id PK
        string FullName
        string Email
        datetime CreatedAt
    }
    Clinic {
        int Id PK
        string Name
        string Address
        string Phone
        bool IsActive
    }
    ClinicWorkingHour {
        int Id PK
        int ClinicId FK
        int DayOfWeek
        time OpenTime
        time CloseTime
        bool IsClosed
    }
    Service {
        int Id PK
        int ClinicId FK
        string Name
        int DurationMinutes
        decimal Price
        bool IsActive
    }
    Specialization {
        int Id PK
        string Name
    }
    Veterinarian {
        int Id PK
        string UserId FK
        int ClinicId FK
        string Title
        bool IsActive
    }
    VeterinarianAvailability {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek
        time StartTime
        time EndTime
        bool IsAvailable
    }
    Pet {
        int Id PK
        string OwnerId FK
        string Name
        string Species
        string Breed
        date BirthDate
        decimal WeightKg
        string PhotoPath
    }
    VaccinationRecord {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        string VaccineName
        date DateAdministered
        date NextDueDate
        string Notes
    }
    Appointment {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        int ServiceId FK
        timestamp StartDateTime
        timestamp EndDateTime
        int DurationMinutes
        decimal Fee
        int Status
        string RejectionReason
        string ExaminationNote
    }
    McpApiToken {
        int Id PK
        string UserId FK
        string Name
        string TokenHash
        datetime CreatedAt
        bool IsRevoked
    }
```

**Veri Tipi Tercihleri:** Randevu başlangıç/bitiş saatleri saat dilimi kayması olmaması için PostgreSQL `timestamp without time zone`, doğum ve aşı tarihleri `date` (`DateOnly`), çalışma saatleri `time` (`TimeOnly`), ücretler ise `numeric(10,2)` olarak yapılandırılmıştır. Randevu tablosundaki `DurationMinutes` ve `Fee` alanları işlem anındaki değerleri saklar; böylece hizmet tarifesi sonradan değişse de geçmiş ciro raporları bozulmaz.

---

## 4. REST API Uçları ve Örnek İstek / Cevaplar

API denetleyicileri (`Controllers/Api/`) veritabanı varlıklarını doğrudan döndürmek yerine DTO sınıfları kullanır, LINQ ile filtreleme/gruplama yapar ve duruma göre `200`, `201`, `400`, `403`, `404` veya `409` HTTP durum kodlarını döner.

| Metot ve Yol | Açıklama | Yetki |
|---|---|---|
| `GET /api/veterinarians?clinicId=&specializationId=&serviceId=` | Aktif veteriner hekimleri LINQ filtreleriyle listeler | Herkese açık |
| `GET /api/veterinarians/available?serviceId=&date=yyyy-MM-dd` | Seçilen hizmet ve tarih için uygun hekim ve boş saat aralıklarını döner | Herkese açık |
| `GET /api/pets/{petId}/vaccinations` | Hayvanın geçmiş ve yaklaşan aşı özetini döner | Giriş yapmış (kendi hayvanı / Veteriner / Admin) |
| `GET /api/reports/services?startDate=&endDate=&clinicId=` | Hizmet türüne göre randevu sayısı ve ciro raporu (`GroupBy` + `Sum`) | Admin |
| `POST /api/appointments` | Yeni randevu oluşturur (`201 Created`, çakışmada `409 Conflict`) | Giriş yapmış |

### Örnek 1 — Belirli Tarih ve Hizmet İçin Uygun Saatler
**İstek:** `GET /api/veterinarians/available?serviceId=2&date=2026-12-23`

**Yanıt (`200 OK`):**
```json
[
  {
    "veterinarianId": 1,
    "veterinarianName": "Uzm. Vet. Hek. Ayşe Demir",
    "clinicName": "Pati Dostu Veteriner Kliniği",
    "serviceId": 2,
    "serviceName": "Karma Aşı",
    "durationMinutes": 20,
    "price": 850.00,
    "date": "2026-12-23",
    "specializations": ["Dermatoloji", "Küçük Hayvan"],
    "availableSlots": [
      { "startTime": "09:00", "endTime": "09:20", "startDateTimeIso": "2026-12-23T09:00" },
      { "startTime": "09:30", "endTime": "09:50", "startDateTimeIso": "2026-12-23T09:30" }
    ]
  }
]
```

### Örnek 2 — Hizmet Türüne Göre Ciro Raporu
**İstek:** `GET /api/reports/services` (Admin oturumu)

**Yanıt (`200 OK`):**
```json
{
  "startDate": null,
  "endDate": null,
  "clinicId": null,
  "grandTotalAppointments": 3,
  "grandTotalRevenue": 1200.00,
  "items": [
    {
      "serviceId": 1,
      "serviceName": "Genel Muayene",
      "clinicName": "Pati Dostu Veteriner Kliniği",
      "totalAppointments": 2,
      "activeOrCompletedAppointments": 2,
      "completedAppointments": 1,
      "totalRevenue": 1200.00
    },
    {
      "serviceId": 2,
      "serviceName": "Karma Aşı",
      "clinicName": "Pati Dostu Veteriner Kliniği",
      "totalAppointments": 1,
      "activeOrCompletedAppointments": 0,
      "completedAppointments": 0,
      "totalRevenue": 0.0
    }
  ]
}
```

### Örnek 3 — Çakışan Randevu Talebi
**İstek:** `POST /api/appointments`

**Yanıt (`409 Conflict`):**
```json
{
  "error": "Seçilen veteriner hekimin 09:00-09:20 saatleri arasında başka bir randevusu bulunduğu için 20 dakikalık 'Karma Aşı' hizmeti çakışmaktadır."
}
```

---

## 5. MCP (Model Context Protocol) Sunucusu

Uygulama `ModelContextProtocol.AspNetCore` paketini kullanarak `/mcp` adresinde Streamable HTTP transport ile MCP sunucusu sağlar.
- Yetkisiz istekler `401 Unauthorized` ile engellenir.
- Kullanıcılar `/McpTokens` sayfasından kendilerine özel Bearer anahtarı üretir; anahtar veritabanında yalnızca SHA-256 özetiyle saklanır.
- Araçlar oturum sahibinin `UserId` bilgisine göre çalışır; bir üye başka bir üyenin hayvanına erişemez.

| Araç | Tür | Görev |
|---|---|---|
| `hizmetleri_listele` | Okuma | Aktif hizmetleri klinik, süre ve ücret bilgileriyle döner |
| `hayvanlarimi_listele` | Okuma | Kullanıcının kayıtlı evcil hayvanlarını döner |
| `uygun_saatler(hizmetId, tarih)` | Okuma | Verilen tarihte ilgili hizmet için uygun hekim ve boş saatleri listeler |
| `asi_takvimi(hayvanAdi)` | Okuma | Kullanıcının belirttiği hayvanın geçmiş ve yaklaşan aşılarını döner |
| `randevu_olustur(hayvanAdi, hizmetId, veterinerId, tarihSaat)` | Yazma | `Bekliyor` durumunda randevu oluşturur; çakışma varsa sebebini döner |

### Örnek MCP Çağrısı (`asi_takvimi`)
`tools/call` — `{"name": "asi_takvimi", "arguments": {"hayvanAdi": "Pamuk"}}`

```json
{
  "basarili": true,
  "hayvan": {
    "PetId": 1,
    "PetName": "Pamuk",
    "Species": "Kedi",
    "Breed": "British Shorthair",
    "UpcomingVaccinations": [
      {
        "VaccineName": "İç-Dış Parazit Uygulaması",
        "DateAdministered": "2026-10-18",
        "NextDueDate": "2026-12-28"
      },
      {
        "VaccineName": "Karma Aşı (FVRCP)",
        "DateAdministered": "2026-01-18",
        "NextDueDate": "2027-01-08"
      }
    ]
  }
}
```

### İstemci Bağlantı Ayarı
```json
{
  "mcpServers": {
    "veteriner-klinik": {
      "type": "http",
      "url": "http://localhost:5172/mcp",
      "headers": {
        "Authorization": "Bearer <MCP_ANAHTARINIZ>"
      }
    }
  }
}
```

---

## 6. Ekran Görüntüleri

### Ana Sayfa ve Klinikler
![Ana Sayfa](docs/screenshots/01-anasayfa.png)

![Klinikler ve Hizmetler](docs/screenshots/02-klinikler-hizmetler.png)

### Üye Paneli (Hayvanlar, Aşı Takvimi ve Canlı Randevu)
![Evcil Hayvanlarım](docs/screenshots/03-evcil-hayvanlar.png)

![Pamuk Detay ve Aşı Takvimi](docs/screenshots/04-pamuk-detay-asi.png)

![Randevu Planlama](docs/screenshots/05-randevu-olustur.png)

### Asistan Anahtarları ve Veteriner Paneli
![MCP Erişim Anahtarları](docs/screenshots/06-mcp-anahtarlar.png)

![Veteriner Hekim Paneli](docs/screenshots/07-veteriner-paneli.png)

### Yönetim Paneli ve Ciro Raporu
![Admin Kontrol Paneli](docs/screenshots/08-admin-paneli.png)

![Hizmet ve Ciro Raporu](docs/screenshots/09-admin-raporlar.png)

### MCP Inspector Üzerinden Canlı Araç Çağrıları
![MCP Inspector asi_takvimi](docs/screenshots/10-mcp-inspector-asi-takvimi.png)

![MCP Inspector uygun_saatler](docs/screenshots/11-mcp-inspector-uygun-saatler.png)

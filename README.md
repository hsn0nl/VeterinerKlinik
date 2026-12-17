# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Proje Başlığı:** PatiDostu — Veteriner Kliniği Randevu ve Hasta Takip Sistemi
- **Öğrenci Numarası, Adı Soyadı:** `b231210011` — Hasan Önal
- **Ders Grubu:** `1.B`
- **GitHub Bağlantısı:** *(GitHub deponuzu oluşturduktan sonra buraya `https://github.com/<kullanici>/<repo>` bağlantısını ekleyiniz)*

---

## 1. Proje Tanıtımı

Bu proje, **ASP.NET Core MVC (.NET 10 LTS)** ve **PostgreSQL** kullanılarak geliştirilmiş kapsamlı bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir. Uygulama; veteriner kliniklerinin çalışma saatlerini ve sundukları hizmetleri, veteriner hekimlerin uzmanlık alanlarını ve müsaitlik saatlerini, hayvan sahiplerinin evcil hayvanlarını, aşı takvimlerini, muayene notlarını ve randevularını tek merkezden yönetir.

Sistemde iş kuralları ortak bir **Servis Katmanı**nda toplanmıştır. MVC sayfaları, **REST API** uçları ve **MCP (Model Context Protocol)** sunucusu aynı servis katmanını kullanarak veri tutarlılığı sağlar.

### Kullanılan Teknolojiler
- **ASP.NET Core MVC (.NET 10 LTS)** & **C#**
- **PostgreSQL** & **Entity Framework Core 10** (`Npgsql.EntityFrameworkCore.PostgreSQL`, Code First & Migration, LINQ)
- **ASP.NET Core Identity** (Rol bazlı yetkilendirme: `Admin`, `Veteriner`, `Uye`)
- **ModelContextProtocol.AspNetCore** (Resmî C# MCP SDK — Streamable HTTP `/mcp` ucu)
- **Bootstrap 5**, **Bootstrap Icons**, **HTML5**, **CSS3**, **JavaScript**, **jQuery** & **jQuery Unobtrusive Validation**

---

## 2. Roller, Güvenlik ve İş Kuralları

- **Admin (`b231210011@sakarya.edu.tr` / `sau`):** Klinikler, çalışma saatleri, hizmetler (süre & ücret), uzmanlık alanları, veteriner hekimler, tüm randevular, evcil hayvanlar, aşı kayıtları ve hizmet bazlı ciro/randevu raporlarını yönetir.
- **Veteriner (`Veteriner` rolü):** Yalnızca kendi randevularını görüntüler, bekleyen randevuları onaylar veya reddeder, tamamlanan randevular için muayene notu girer, kendi müsaitlik saatlerini ve hasta aşı kayıtlarını yönetir.
- **Üye / Hayvan Sahibi (`Uye` rolü):** Kayıt olur, kendi evcil hayvanları için tam CRUD (isteğe bağlı fotoğraf yükleme dahil), aşı takvimi CRUD, uygun saatlere göre randevu alma ve kendi MCP erişim anahtarlarını yönetme işlemlerini gerçekleştirir.
- **IDOR (Nesne Düzeyinde Yetkilendirme) Koruması:** Bir üye adres çubuğunda veya API/MCP isteğinde `id` ya da hayvan adı değiştirerek başka bir üyeye ait evcil hayvana, aşı kaydına veya randevuya erişemez (`403 Forbidden`).
- **Hizmet Süresi Dahil Çakışma Kontrolü:** Randevu oluşturulurken veya güncellenirken kliniğin çalışma saati, hekimin müsaitlik saati, hekimin ilgili hizmeti verebilmesi ve hekimin mevcut randevularıyla `[Başlangıç, Başlangıç + HizmetSüresi]` kesişimi kontrol edilir.
- **İstemci & Sunucu Doğrulaması:** Tüm formlarda DataAnnotations + jQuery Unobtrusive Validation (istemci) ve `ModelState` + Servis katmanı doğrulamaları (sunucu) aktif olarak çalışır.

---

## 3. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    ApplicationUser ||--o{ Pet : "sahip olur"
    ApplicationUser ||--o| Veterinarian : "hekim profili"
    ApplicationUser ||--o{ McpApiToken : "erisim anahtari"

    Clinic ||--o{ ClinicWorkingHour : "calisma saatleri"
    Clinic ||--o{ Service : "hizmet sunar"
    Clinic ||--o{ Veterinarian : "calisir"

    Veterinarian ||--o{ VeterinarianAvailability : "musaitlik"
    Veterinarian ||--o{ VeterinarianSpecialization : "uzmanliklar"
    Specialization ||--o{ VeterinarianSpecialization : "atanir"

    Veterinarian ||--o{ VeterinarianService : "verebilir"
    Service ||--o{ VeterinarianService : "hekimlerce verilir"

    Pet ||--o{ VaccinationRecord : "asi gecmisi"
    Veterinarian ||--o{ VaccinationRecord : "uygular"

    Pet ||--o{ Appointment : "randevu alir"
    Veterinarian ||--o{ Appointment : "bakar"
    Service ||--o{ Appointment : "hizmet secilir"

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

---

## 4. Kurulum ve Çalıştırma

> **Güvenlik Notu:** Depoda (`appsettings.json` dahil) gerçek veritabanı parolası veya API anahtarı bulunmaz. Bağlantı dizesi yerel **User Secrets** üzerinden yapılandırılır.

```bash
# 1. PostgreSQL bağlantı dizesini yerel User Secrets içine kaydedin
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=veteriner_klinik;Username=postgres;Password=PAROLANIZ" --project src/VeterinerKlinik.Web

# 2. EF Core migration'ı veritabanına uygulayın
dotnet tool restore
dotnet tool run dotnet-ef database update --project src/VeterinerKlinik.Web

# 3. Uygulamayı başlatın (SeedData otomatik olarak rolleri, admin hesabını ve örnek verileri oluşturur)
dotnet run --project src/VeterinerKlinik.Web
```

### Hazır Test Hesapları
| Rol | E-posta | Şifre |
|---|---|---|
| **Admin** | `b231210011@sakarya.edu.tr` | `sau` |
| **Veteriner** | `vet.ayse@patidostu.local` | `Vet123!` |
| **Üye (Pamuk & Karabaş)** | `uye@patidostu.local` | `Uye123!` |
| **Üye 2 (Boncuk — IDOR testi için)** | `uye2@patidostu.local` | `Uye123!` |

---

## 5. REST API Uçları ve Örnek İstek / Cevaplar

Tüm API uçları entity yerine **DTO** döndürür, LINQ filtrelemeleri kullanır ve uygun HTTP durum kodlarını (`200`, `201`, `400`, `401`, `403`, `404`, `409`) üretir.

| Metot & Uç | Açıklama | Yetki |
|---|---|---|
| `GET /api/veterinarians?clinicId=&specializationId=&serviceId=` | Tüm aktif veteriner hekimleri LINQ filtreleriyle listeler | Herkese açık |
| `GET /api/veterinarians/available?serviceId=&date=yyyy-MM-dd` | Seçilen hizmet ve tarih için uygun hekimleri ve boş saat dilimlerini döner | Herkese açık |
| `GET /api/pets/{petId}/vaccinations` | Evcil hayvanın geçmiş ve yaklaşan aşılarını döner (IDOR korumalı) | Giriş yapmış (`Uye` kendi hayvanı, `Veteriner`, `Admin`) |
| `GET /api/reports/services?startDate=&endDate=&clinicId=` | Hizmet türüne göre randevu sayısı ve ciro raporu (`GroupBy` + `Sum`) | `Admin` |
| `POST /api/appointments` | Yeni randevu oluşturur (`201 Created`, çakışmada `409 Conflict`) | Giriş yapmış (`Uye`, `Admin`) |

### Örnek İstek 1: Uygun Hekim ve Saatleri Getirme
`GET /api/veterinarians/available?serviceId=2&date=2026-12-22`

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
    "date": "2026-12-22",
    "specializations": ["Küçük Hayvan", "Dermatoloji"],
    "availableSlots": [
      { "startTime": "09:30", "endTime": "09:50", "startDateTimeIso": "2026-12-22T09:30" },
      { "startTime": "10:00", "endTime": "10:20", "startDateTimeIso": "2026-12-22T10:00" }
    ]
  }
]
```

### Örnek İstek 2: Hizmet Türüne Göre Randevu ve Ciro Raporu (Admin)
`GET /api/reports/services`

```json
{
  "startDate": null,
  "endDate": null,
  "clinicId": null,
  "grandTotalAppointments": 4,
  "grandTotalRevenue": 2050.00,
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
      "totalAppointments": 2,
      "activeOrCompletedAppointments": 1,
      "completedAppointments": 1,
      "totalRevenue": 850.00
    }
  ]
}
```

### Örnek İstek 3: Çakışan Randevuda Hata Cevabı (`409 Conflict`)
`POST /api/appointments`
```json
{
  "error": "Seçilen veteriner hekimin 09:30-09:50 saatleri arasında başka bir randevusu bulunduğu için 20 dakikalık 'Karma Aşı' hizmeti çakışmaktadır."
}
```

---

## 6. Yapay Zekâ Entegrasyonu — MCP (Model Context Protocol) Sunucusu

Uygulama, resmî `ModelContextProtocol.AspNetCore` paketi ile `/mcp` adresinden **Streamable HTTP** MCP sunucusu sunar.
- `/mcp` ucu `McpBearer` (`Authorization: Bearer vk_...`) şeması ile korunur; yetkisiz istekler `401 Unauthorized` döner.
- Her kullanıcı web arayüzündeki **MCP Anahtarlarım** (`/McpTokens`) sayfasından kendine özel anahtar üretip iptal edebilir.
- Araçlar yalnızca kimliği doğrulanmış kullanıcının kendi evcil hayvanlarını görür ve işlem yapar; tüm iş kurallarını MVC ve REST API ile ortak servis katmanından alır.

### Sunulan MCP Araçları
| Araç Adı | Tür | Açıklama |
|---|---|---|
| `hizmetleri_listele` | Okuma | Kliniklerdeki aktif hizmetleri, süre ve ücretleriyle listeler |
| `hayvanlarimi_listele` | Okuma | Oturum açmış kullanıcının kayıtlı evcil hayvanlarını listeler |
| `uygun_saatler(hizmetId, tarih)` | Okuma | Belirtilen günde seçili hizmet için boş hekim ve saatleri döner |
| `asi_takvimi(hayvanAdi)` | Okuma | Kullanıcının belirttiği hayvanın (ör. *Pamuk*) geçmiş ve yaklaşan aşılarını döner |
| `randevu_olustur(hayvanAdi, hizmetId, veterinerId, tarihSaat)` | **Yazma** | `Bekliyor` durumunda randevu oluşturur; çakışma varsa nedenini açıklar |

### Örnek MCP Çağrısı (`asi_takvimi`) ve Yanıtı
**Soru:** *"Pamuk'un bir sonraki aşısı ne zaman?"* (`tools/call` -> `asi_takvimi`, `{"hayvanAdi": "Pamuk"}`)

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
        "DateAdministered": "2026-10-17",
        "NextDueDate": "2026-12-27"
      },
      {
        "VaccineName": "Karma Aşı (FVRCP)",
        "DateAdministered": "2026-01-17",
        "NextDueDate": "2027-01-07"
      },
      {
        "VaccineName": "Kuduz Aşısı",
        "DateAdministered": "2026-02-17",
        "NextDueDate": "2027-02-10"
      }
    ]
  }
}
```

### MCP Inspector / İstemci Bağlantı Ayarı
```json
{
  "mcpServers": {
    "veteriner-klinik": {
      "type": "http",
      "url": "http://localhost:5000/mcp",
      "headers": {
        "Authorization": "Bearer <MCP_ANAHTARINIZ>"
      }
    }
  }
}
```

---

## 7. Ekran Görüntüleri

### Ana Sayfa ve Klinikler / Hizmetler
![Ana Sayfa](docs/screenshots/01-anasayfa.png)

![Klinikler ve Hizmetler](docs/screenshots/02-klinikler-hizmetler.png)

### Hayvan Sahibi (Üye) Paneli — Evcil Hayvanlar, Aşı Takvimi ve Canlı Randevu
![Evcil Hayvanlarım](docs/screenshots/03-evcil-hayvanlar.png)

![Pamuk Detay ve Aşı Takvimi](docs/screenshots/04-pamuk-detay-asi.png)

![REST API Destekli Randevu Oluşturma](docs/screenshots/05-randevu-olustur.png)

### MCP Erişim Anahtarları ve Veteriner Hekim Paneli
![MCP Erişim Anahtarlarım](docs/screenshots/06-mcp-anahtarlar.png)

![Veteriner Hekim Paneli](docs/screenshots/07-veteriner-paneli.png)

### Admin Paneli ve Hizmet Bazlı Ciro Raporu
![Admin Kontrol Paneli](docs/screenshots/08-admin-paneli.png)

![Admin Hizmet ve Ciro Raporu](docs/screenshots/09-admin-raporlar.png)

### MCP İstemci Çağrıları (MCP Inspector)
![MCP Inspector - asi_takvimi Çağrısı](docs/screenshots/10-mcp-inspector-asi-takvimi.png)

![MCP Inspector - uygun_saatler Çağrısı](docs/screenshots/11-mcp-inspector-uygun-saatler.png)


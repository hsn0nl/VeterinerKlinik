# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası, Adı Soyadı:** `b231210011` — Hasan Önal
- **Ders Grubu:** `1.B`
- **GitHub Bağlantısı:** *(GitHub deposu oluşturulduktan sonra eklenecektir)*

---

## Proje Hakkında

Bu proje, **ASP.NET Core MVC (.NET 10 LTS)** ve **PostgreSQL** kullanılarak geliştirilen bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.

### Temel Özellikler
- **Klinik & Hizmet Yönetimi:** Çoklu klinik desteği, günlük çalışma saatleri, sunulan hizmetlerin süre ve ücret tanımları.
- **Veteriner Hekim Yönetimi:** Uzmanlık alanları, hekimlerin verebildiği hizmetler ve müsaitlik saatleri.
- **Hayvan Sahibi & Evcil Hayvan Takibi:** Üyelik, evcil hayvan CRUD (isteğe bağlı fotoğraf yükleme), aşı kayıtları ve tamamlanan randevular için muayene notları.
- **Randevu Sistemi:** Hizmet süresini ve hekim müsaitliğini dikkate alan çakışma kontrolü, Admin/Veteriner onay ve ret mekanizması.
- **Rol Bazlı Yetkilendirme & IDOR Koruması:** `Admin`, `Veteriner` ve `Uye` rolleri ile nesne düzeyinde erişim kontrolü.
- **REST API:** LINQ sorguları, DTO dönüşleri ve doğru HTTP durum kodları ile raporlama ve randevu uygunluk uçları.
- **MCP (Model Context Protocol) Sunucusu:** Yapay zekâ asistanlarının doğrudan uygulama servis katmanını kullanarak bilgi sorgulayabildiği ve randevu oluşturabildiği yetkilendirilmiş araçlar (`uygun_saatler`, `asi_takvimi`, `randevu_olustur` vb.).

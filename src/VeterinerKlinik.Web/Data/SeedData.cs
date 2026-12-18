using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.Enums;

namespace VeterinerKlinik.Web.Data;

public static class SeedData
{
    public const string RoleAdmin = "Admin";
    public const string RoleVeteriner = "Veteriner";
    public const string RoleUye = "Uye";

    private static readonly string[] CheckupNotes =
    [
        "Genel fiziksel muayene normal. Ateş 38.4°C, kalp ve akciğer sesleri temiz.",
        "Kilo kontrolü yapıldı, vücut kondisyon skoru ideal (5/9). Mama düzenine devam önerildi.",
        "Kulak kanalları temiz, lenf düğümleri normal büyüklükte. Herhangi bir bulguya rastlanmadı.",
        "Hafif halsizlik şikâyeti ile geldi. Sıvı alımı ve dinlenme önerildi; 5 gün sonra kontrol planlandı.",
        "Ağız içi muayenede hafif diş taşı oluşumu gözlendi. Yıllık diş bakımı hatırlatıldı.",
        "İştah ve enerji düzeyi iyi. Mevsimsel tüy dökülmesi için omega-3 takviyesi önerildi.",
        "Rutin yıllık sağlık taraması tamamlandı. Bir sonraki kontrol 6 ay sonra planlandı.",
        "Tırnak kesimi yapıldı, pati yastıkları kontrol edildi; herhangi bir tahriş yok."
    ];

    private static readonly string[] VaccineNotes =
    [
        "Aşı uygulaması sorunsuz tamamlandı. 24 saat boyunca yorucu aktiviteden kaçınılması önerildi.",
        "Enjeksiyon bölgesi normal, alerjik reaksiyon gözlenmedi. Karne işlendi.",
        "Yıllık tekrar dozu uygulandı. Bir sonraki hatırlatma tarihi sisteme kaydedildi.",
        "Aşı öncesi ateş ölçümü (38.3°C) ve genel kontrol uygun bulundu, doz yapıldı.",
        "İlk 20 dakikalık gözlem tamamlandı, hasta iyi durumda taburcu edildi."
    ];

    private static readonly string[] DentalAndDermaNotes =
    [
        "Ultrasonik diş taşı temizliği ve polisaj tamamlandı. Yumuşak mama 2 gün önerildi.",
        "Deri kazıntısı negatif. Hafif alerjik kızarıklık için hipoalerjenik şampuan reçete edildi.",
        "Kulak dışı mantar şüphesi için sitoloji alındı. Damla tedavisine 7 gün başlandı.",
        "Tüy dökülmesi azalmış, yeni tüy çıkışı sağlıklı. Tedaviye 10 gün daha devam edilecek."
    ];

    private static readonly string[] SurgeryNotes =
    [
        "Kısırlaştırma operasyonu komplikasyonsuz tamamlandı. Yakalık takıldı, 3 gün sonra dikiş kontrolü var.",
        "Operasyon sonrası kontrol: yara hattı kuru ve temiz, iyileşme gayet iyi."
    ];

    private static readonly string[] GroomNotes =
    [
        "Hijyenik tıraş, tırnak kesimi ve kulak temizliği tamamlandı.",
        "Tüy bakımı ve tarama işlemi yapıldı. Deri altında herhangi bir parazit veya kitle görülmedi.",
        "Mevsimsel tüy inceltme ve banyo uygulaması sorunsuz tamamlandı."
    ];

    private static readonly string[] RejectionReasons =
    [
        "Aynı saatte acil cerrahi operasyon planlandığı için randevu uygun görülmedi.",
        "Hekimin kongre/eğitim programı nedeniyle ilgili gün değiştirilmelidir.",
        "İşlem öncesi açlık süresi sağlanamadığından ileri bir saate yeniden planlanmalıdır.",
        "Klinik yoğunluğu nedeniyle farklı bir tarih veya hekim seçilmesi rica olunur."
    ];

    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        // Hızlı başlangıç: veritabanı zaten doluysa Identity rol/kullanıcı sorgularını atla
        if (await context.Clinics.AsNoTracking().AnyAsync() && await context.Users.AsNoTracking().AnyAsync())
        {
            return;
        }

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        // 1. Roller
        string[] roles = [RoleAdmin, RoleVeteriner, RoleUye];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 2. Admin kullanıcısı (b231210011@sakarya.edu.tr / sau)
        await EnsureUserAsync(
            userManager,
            "b231210011@sakarya.edu.tr",
            "sau",
            "Hasan Önal (Admin)",
            RoleAdmin,
            DateTime.UtcNow.AddMonths(-24));

        // Eğer ilk kurulum verileri zaten varsa tekrar ekleme
        if (await context.Clinics.AnyAsync())
        {
            return;
        }

        var rng = new Random(20261218);
        var today = DateOnly.FromDateTime(DateTime.Today);

        // 3. Klinikler ve çalışma saatleri
        var clinic1 = new Clinic
        {
            Name = "Pati Dostu Veteriner Kliniği",
            Address = "Kemalpaşa Mah. Üniversite Cad. No:42 Serdivan / Sakarya",
            Phone = "0264 555 10 20",
            Description = "Küçük hayvan, cerrahi ve koruyucu hekimlik alanlarında tam donanımlı merkez klinik.",
            IsActive = true,
            WorkingHours = BuildDefaultWorkingHours(saturdayClose: new TimeOnly(18, 0))
        };

        var clinic2 = new Clinic
        {
            Name = "Sakarya Merkez Veteriner Kliniği",
            Address = "Cumhuriyet Mah. Atatürk Bulvarı No:18 Adapazarı / Sakarya",
            Phone = "0264 555 30 40",
            Description = "Egzotik hayvan bakımı, dermatoloji ve diş sağlığı odaklı şube klinik.",
            IsActive = true,
            WorkingHours = BuildDefaultWorkingHours(saturdayClose: new TimeOnly(16, 0))
        };

        context.Clinics.AddRange(clinic1, clinic2);
        await context.SaveChangesAsync();

        // 4. Uzmanlık Alanları
        var specKucuk = new Specialization { Name = "Küçük Hayvan", Description = "Kedi ve köpek iç hastalıkları ile koruyucu hekimlik." };
        var specCerrahi = new Specialization { Name = "Cerrahi", Description = "Yumuşak doku ve ortopedik cerrahi operasyonlar." };
        var specDermatoloji = new Specialization { Name = "Dermatoloji", Description = "Cilt, tüy ve alerji hastalıkları tanı ve tedavisi." };
        var specEgzotik = new Specialization { Name = "Egzotik Hayvan", Description = "Kuş, kemirgen ve sürüngen sağlığı." };
        var specDis = new Specialization { Name = "Diş Hekimliği", Description = "Ağız ve diş sağlığı, diş taşı temizliği." };

        context.Specializations.AddRange(specKucuk, specCerrahi, specDermatoloji, specEgzotik, specDis);
        await context.SaveChangesAsync();

        // 5. Hizmetler
        var srvMuayene1 = new Service { ClinicId = clinic1.Id, Name = "Genel Muayene", Description = "Kapsamlı fiziksel muayene ve sağlık değerlendirmesi.", DurationMinutes = 30, Price = 600m, IsActive = true };
        var srvKarmaAsi1 = new Service { ClinicId = clinic1.Id, Name = "Karma Aşı", Description = "Kedi ve köpekler için yıllık karma koruyucu aşı uygulaması.", DurationMinutes = 20, Price = 850m, IsActive = true };
        var srvKuduz1 = new Service { ClinicId = clinic1.Id, Name = "Kuduz Aşısı", Description = "Zorunlu yıllık kuduz aşısı ve karne işlemesi.", DurationMinutes = 20, Price = 500m, IsActive = true };
        var srvKisirlastirma1 = new Service { ClinicId = clinic1.Id, Name = "Kısırlaştırma", Description = "Anestezi ve operasyon sonrası gözlem dahil kısırlaştırma işlemi.", DurationMinutes = 90, Price = 4500m, IsActive = true };
        var srvTiras1 = new Service { ClinicId = clinic1.Id, Name = "Tıraş ve Bakım", Description = "Hijyenik tıraş, tırnak kesimi ve kulak temizliği.", DurationMinutes = 60, Price = 900m, IsActive = true };

        var srvMuayene2 = new Service { ClinicId = clinic2.Id, Name = "Genel Muayene", Description = "Egzotik ve küçük hayvanlar için genel muayene.", DurationMinutes = 30, Price = 650m, IsActive = true };
        var srvDis2 = new Service { ClinicId = clinic2.Id, Name = "Diş Temizliği", Description = "Ultrasonik diş taşı temizliği ve ağız bakımı.", DurationMinutes = 45, Price = 1800m, IsActive = true };
        var srvDerma2 = new Service { ClinicId = clinic2.Id, Name = "Dermatolojik Kontrol", Description = "Deri kazıntısı, mantar ve alerji muayenesi.", DurationMinutes = 40, Price = 1100m, IsActive = true };

        var allServices = new[] { srvMuayene1, srvKarmaAsi1, srvKuduz1, srvKisirlastirma1, srvTiras1, srvMuayene2, srvDis2, srvDerma2 };
        context.Services.AddRange(allServices);
        await context.SaveChangesAsync();

        // 6. Veteriner Hekimler (5 hekim)
        var vetUser1 = await EnsureUserAsync(userManager, "vet.ayse@patidostu.local", "Vet123!", "Ayşe Demir", RoleVeteriner, DateTime.UtcNow.AddMonths(-24));
        var vetUser2 = await EnsureUserAsync(userManager, "vet.mehmet@patidostu.local", "Vet123!", "Mehmet Kaya", RoleVeteriner, DateTime.UtcNow.AddMonths(-23));
        var vetUser3 = await EnsureUserAsync(userManager, "vet.zeynep@patidostu.local", "Vet123!", "Zeynep Arslan", RoleVeteriner, DateTime.UtcNow.AddMonths(-22));
        var vetUser4 = await EnsureUserAsync(userManager, "vet.emre@patidostu.local", "Vet123!", "Emre Karahan", RoleVeteriner, DateTime.UtcNow.AddMonths(-18));
        var vetUser5 = await EnsureUserAsync(userManager, "vet.selin@patidostu.local", "Vet123!", "Selin Yıldırım", RoleVeteriner, DateTime.UtcNow.AddMonths(-15));

        var vet1 = new Veterinarian
        {
            UserId = vetUser1.Id, ClinicId = clinic1.Id, Title = "Uzm. Vet. Hek.",
            Bio = "10 yıllık küçük hayvan iç hastalıkları ve aşılama deneyimi.", IsActive = true,
            Specializations =
            [
                new VeterinarianSpecialization { SpecializationId = specKucuk.Id },
                new VeterinarianSpecialization { SpecializationId = specDermatoloji.Id }
            ],
            Services =
            [
                new Models.Entities.VeterinarianService { ServiceId = srvMuayene1.Id },
                new Models.Entities.VeterinarianService { ServiceId = srvKarmaAsi1.Id },
                new Models.Entities.VeterinarianService { ServiceId = srvKuduz1.Id },
                new Models.Entities.VeterinarianService { ServiceId = srvTiras1.Id }
            ],
            Availabilities = BuildVetAvailabilities(new TimeOnly(9, 0), new TimeOnly(17, 0))
        };

        var vet2 = new Veterinarian
        {
            UserId = vetUser2.Id, ClinicId = clinic1.Id, Title = "Vet. Hek.",
            Bio = "Yumuşak doku cerrahisi ve ortopedi uzmanı.", IsActive = true,
            Specializations =
            [
                new VeterinarianSpecialization { SpecializationId = specCerrahi.Id },
                new VeterinarianSpecialization { SpecializationId = specKucuk.Id }
            ],
            Services =
            [
                new Models.Entities.VeterinarianService { ServiceId = srvMuayene1.Id },
                new Models.Entities.VeterinarianService { ServiceId = srvKisirlastirma1.Id },
                new Models.Entities.VeterinarianService { ServiceId = srvKarmaAsi1.Id }
            ],
            Availabilities = BuildVetAvailabilities(new TimeOnly(10, 0), new TimeOnly(18, 0))
        };

        var vet3 = new Veterinarian
        {
            UserId = vetUser3.Id, ClinicId = clinic2.Id, Title = "Uzm. Vet. Hek.",
            Bio = "Egzotik hayvanlar, dermatoloji ve diş sağlığı alanında uzman.", IsActive = true,
            Specializations =
            [
                new VeterinarianSpecialization { SpecializationId = specEgzotik.Id },
                new VeterinarianSpecialization { SpecializationId = specDis.Id },
                new VeterinarianSpecialization { SpecializationId = specDermatoloji.Id }
            ],
            Services =
            [
                new Models.Entities.VeterinarianService { ServiceId = srvMuayene2.Id },
                new Models.Entities.VeterinarianService { ServiceId = srvDis2.Id },
                new Models.Entities.VeterinarianService { ServiceId = srvDerma2.Id }
            ],
            Availabilities = BuildVetAvailabilities(new TimeOnly(9, 30), new TimeOnly(16, 0))
        };

        var vet4 = new Veterinarian
        {
            UserId = vetUser4.Id, ClinicId = clinic1.Id, Title = "Uzm. Vet. Hek.",
            Bio = "Cerrahi operasyonlar, anestezi yönetimi ve koruyucu hekimlik.", IsActive = true,
            Specializations =
            [
                new VeterinarianSpecialization { SpecializationId = specCerrahi.Id },
                new VeterinarianSpecialization { SpecializationId = specDis.Id }
            ],
            Services =
            [
                new Models.Entities.VeterinarianService { ServiceId = srvMuayene1.Id },
                new Models.Entities.VeterinarianService { ServiceId = srvKisirlastirma1.Id },
                new Models.Entities.VeterinarianService { ServiceId = srvKuduz1.Id },
                new Models.Entities.VeterinarianService { ServiceId = srvTiras1.Id }
            ],
            Availabilities = BuildVetAvailabilities(new TimeOnly(9, 0), new TimeOnly(18, 0))
        };

        var vet5 = new Veterinarian
        {
            UserId = vetUser5.Id, ClinicId = clinic2.Id, Title = "Vet. Hek.",
            Bio = "Kedi-köpek iç hastalıkları, egzotik canlılar ve ağız sağlığı.", IsActive = true,
            Specializations =
            [
                new VeterinarianSpecialization { SpecializationId = specKucuk.Id },
                new VeterinarianSpecialization { SpecializationId = specEgzotik.Id }
            ],
            Services =
            [
                new Models.Entities.VeterinarianService { ServiceId = srvMuayene2.Id },
                new Models.Entities.VeterinarianService { ServiceId = srvDis2.Id },
                new Models.Entities.VeterinarianService { ServiceId = srvDerma2.Id }
            ],
            Availabilities = BuildVetAvailabilities(new TimeOnly(9, 0), new TimeOnly(17, 0))
        };

        var allVets = new[] { vet1, vet2, vet3, vet4, vet5 };
        context.Veterinarians.AddRange(allVets);
        await context.SaveChangesAsync();

        // 7. Üyeler (14 hayvan sahibi — 2 yıllık döneme yayılmış kayıt tarihleri)
        var member1 = await EnsureUserAsync(userManager, "uye@patidostu.local", "Uye123!", "Ahmet Yılmaz", RoleUye, DateTime.UtcNow.AddMonths(-22));
        var member2 = await EnsureUserAsync(userManager, "uye2@patidostu.local", "Uye123!", "Elif Çelik", RoleUye, DateTime.UtcNow.AddMonths(-21));
        var m3 = await EnsureUserAsync(userManager, "merve.aydin@ornek.local", "Uye123!", "Merve Aydın", RoleUye, DateTime.UtcNow.AddMonths(-20));
        var m4 = await EnsureUserAsync(userManager, "burak.yildiz@ornek.local", "Uye123!", "Burak Yıldız", RoleUye, DateTime.UtcNow.AddMonths(-19));
        var m5 = await EnsureUserAsync(userManager, "zehra.sahin@ornek.local", "Uye123!", "Zehra Şahin", RoleUye, DateTime.UtcNow.AddMonths(-17));
        var m6 = await EnsureUserAsync(userManager, "caner.koc@ornek.local", "Uye123!", "Caner Koç", RoleUye, DateTime.UtcNow.AddMonths(-16));
        var m7 = await EnsureUserAsync(userManager, "selin.ozturk@ornek.local", "Uye123!", "Selin Öztürk", RoleUye, DateTime.UtcNow.AddMonths(-14));
        var m8 = await EnsureUserAsync(userManager, "oguzhan.ari@ornek.local", "Uye123!", "Oğuzhan Arı", RoleUye, DateTime.UtcNow.AddMonths(-12));
        var m9 = await EnsureUserAsync(userManager, "derya.kilic@ornek.local", "Uye123!", "Derya Kılıç", RoleUye, DateTime.UtcNow.AddMonths(-10));
        var m10 = await EnsureUserAsync(userManager, "emirhan.aksoy@ornek.local", "Uye123!", "Emirhan Aksoy", RoleUye, DateTime.UtcNow.AddMonths(-9));
        var m11 = await EnsureUserAsync(userManager, "gulsah.polat@ornek.local", "Uye123!", "Gülşah Polat", RoleUye, DateTime.UtcNow.AddMonths(-7));
        var m12 = await EnsureUserAsync(userManager, "tugba.eren@ornek.local", "Uye123!", "Tuğba Eren", RoleUye, DateTime.UtcNow.AddMonths(-5));
        var m13 = await EnsureUserAsync(userManager, "furkan.cetin@ornek.local", "Uye123!", "Furkan Çetin", RoleUye, DateTime.UtcNow.AddMonths(-3));
        var m14 = await EnsureUserAsync(userManager, "seda.korkmaz@ornek.local", "Uye123!", "Seda Korkmaz", RoleUye, DateTime.UtcNow.AddMonths(-2));

        // 8. Evcil Hayvanlar (22 adet — gerçekçi portre fotoğraflarıyla)
        var pamuk = NewPet(member1.Id, "Pamuk", "Kedi", "British Shorthair", today.AddYears(-3).AddMonths(-2), 4.2m, "/images/demo-pets/pamuk.jpg", 22);
        var karabas = NewPet(member1.Id, "Karabaş", "Köpek", "Golden Retriever", today.AddYears(-4).AddMonths(-5), 28.5m, "/images/demo-pets/karabas.jpg", 21);
        var limon = NewPet(member1.Id, "Limon", "Kuş", "Muhabbet Kuşu", today.AddYears(-1).AddMonths(-8), 0.1m, "/images/demo-pets/limon.jpg", 14);

        var boncuk = NewPet(member2.Id, "Boncuk", "Kedi", "Tekir", today.AddYears(-2).AddMonths(-6), 3.7m, "/images/demo-pets/boncuk.jpg", 21);
        var badem = NewPet(member2.Id, "Badem", "Tavşan", "Holland Lop", today.AddYears(-1).AddMonths(-4), 1.6m, "/images/demo-pets/badem.jpg", 12);

        var duman = NewPet(m3.Id, "Duman", "Kedi", "Scottish Fold", today.AddYears(-3).AddMonths(-1), 4.6m, "/images/demo-pets/duman.jpg", 20);
        var tarcin = NewPet(m3.Id, "Tarçın", "Köpek", "Pomeranian", today.AddYears(-2).AddMonths(-3), 3.2m, "/images/demo-pets/tarcin.jpg", 18);
        var pasa = NewPet(m4.Id, "Paşa", "Köpek", "Labrador Retriever", today.AddYears(-5).AddMonths(-2), 31.0m, "/images/demo-pets/pasa.jpg", 19);
        var mia = NewPet(m4.Id, "Mia", "Kedi", "British Shorthair", today.AddYears(-1).AddMonths(-11), 3.9m, "/images/demo-pets/pamuk.jpg", 16);
        var ares = NewPet(m5.Id, "Ares", "Köpek", "Golden Retriever", today.AddYears(-3).AddMonths(-9), 30.2m, "/images/demo-pets/karabas.jpg", 17);
        var zeytin = NewPet(m6.Id, "Zeytin", "Kedi", "Tekir", today.AddYears(-2).AddMonths(-8), 4.0m, "/images/demo-pets/boncuk.jpg", 16);
        var loki = NewPet(m6.Id, "Loki", "Kuş", "Muhabbet Kuşu", today.AddYears(-1).AddMonths(-2), 0.1m, "/images/demo-pets/limon.jpg", 11);
        var maya = NewPet(m7.Id, "Maya", "Kedi", "Scottish Fold", today.AddYears(-2).AddMonths(-5), 4.1m, "/images/demo-pets/duman.jpg", 14);
        var cakil = NewPet(m8.Id, "Çakıl", "Köpek", "Pomeranian", today.AddYears(-1).AddMonths(-10), 2.9m, "/images/demo-pets/tarcin.jpg", 12);
        var kopuk = NewPet(m9.Id, "Köpük", "Tavşan", "Holland Lop", today.AddYears(-1).AddMonths(-3), 1.4m, "/images/demo-pets/badem.jpg", 10);
        var ruzgar = NewPet(m10.Id, "Rüzgar", "Köpek", "Labrador Retriever", today.AddYears(-4).AddMonths(-1), 29.8m, "/images/demo-pets/pasa.jpg", 9);
        var hera = NewPet(m10.Id, "Hera", "Kedi", "British Shorthair", today.AddYears(-2).AddMonths(-1), 3.8m, "/images/demo-pets/pamuk.jpg", 8);
        var sans = NewPet(m11.Id, "Şans", "Köpek", "Golden Retriever", today.AddYears(-3).AddMonths(-3), 27.4m, "/images/demo-pets/karabas.jpg", 7);
        var pofuduk = NewPet(m12.Id, "Pofuduk", "Kedi", "Scottish Fold", today.AddYears(-1).AddMonths(-7), 3.5m, "/images/demo-pets/duman.jpg", 5);
        var mars = NewPet(m13.Id, "Mars", "Kedi", "Tekir", today.AddYears(-2).AddMonths(-2), 4.3m, "/images/demo-pets/boncuk.jpg", 3);
        var findik = NewPet(m13.Id, "Fındık", "Tavşan", "Holland Lop", today.AddMonths(-10), 1.2m, "/images/demo-pets/badem.jpg", 3);
        var bulut = NewPet(m14.Id, "Bulut", "Köpek", "Pomeranian", today.AddMonths(-9), 2.4m, "/images/demo-pets/tarcin.jpg", 2);

        var allPets = new[]
        {
            pamuk, karabas, limon, boncuk, badem, duman, tarcin, pasa, mia, ares,
            zeytin, loki, maya, cakil, kopuk, ruzgar, hera, sans, pofuduk, mars, findik, bulut
        };
        context.Pets.AddRange(allPets);
        await context.SaveChangesAsync();

        // 9. Çok yıllı Aşı Kayıtları (2025 geçmiş dozlar + 2026 tekrarlar + 2027 yaklaşan + gecikmiş dozlar)
        var vaccinations = new List<VaccinationRecord>
        {
            // Pamuk (2025 & 2026 & yaklaşan 2027)
            new() { PetId = pamuk.Id, VaccineName = "Karma Aşı (FVRCP)", DateAdministered = today.AddMonths(-23), NextDueDate = today.AddMonths(-11), Notes = "2025 yılı yıllık doz uygulandı.", VeterinarianId = vet1.Id },
            new() { PetId = pamuk.Id, VaccineName = "Kuduz Aşısı", DateAdministered = today.AddMonths(-22), NextDueDate = today.AddMonths(-10), Notes = "2025 zorunlu kuduz dozu.", VeterinarianId = vet1.Id },
            new() { PetId = pamuk.Id, VaccineName = "Karma Aşı (FVRCP)", DateAdministered = today.AddMonths(-11), NextDueDate = today.AddDays(21), Notes = "2026 doz sorunsuz tamamlandı.", VeterinarianId = vet1.Id },
            new() { PetId = pamuk.Id, VaccineName = "Kuduz Aşısı", DateAdministered = today.AddMonths(-10), NextDueDate = today.AddDays(55), Notes = "Yıllık tekrar dozu planlandı.", VeterinarianId = vet1.Id },
            new() { PetId = pamuk.Id, VaccineName = "İç-Dış Parazit Uygulaması", DateAdministered = today.AddMonths(-2), NextDueDate = today.AddDays(10), Notes = "3 aylık periyodik koruma.", VeterinarianId = vet1.Id },

            // Karabaş
            new() { PetId = karabas.Id, VaccineName = "Köpek Karma Aşısı (DHPPi-L)", DateAdministered = today.AddMonths(-18), NextDueDate = today.AddMonths(-6), Notes = "2025 yıllık doz.", VeterinarianId = vet2.Id },
            new() { PetId = karabas.Id, VaccineName = "Köpek Karma Aşısı (DHPPi-L)", DateAdministered = today.AddMonths(-6), NextDueDate = today.AddMonths(6), Notes = "Genel durumu gayet iyi.", VeterinarianId = vet2.Id },
            new() { PetId = karabas.Id, VaccineName = "Kuduz Aşısı", DateAdministered = today.AddMonths(-7), NextDueDate = today.AddMonths(5), Notes = "Karne işlendi.", VeterinarianId = vet4.Id },

            // Boncuk (Üye 2 — IDOR test hedefi)
            new() { PetId = boncuk.Id, VaccineName = "Karma Aşı (FVRCP)", DateAdministered = today.AddMonths(-17), NextDueDate = today.AddMonths(-5), Notes = "2025 yıllık tekrar.", VeterinarianId = vet1.Id },
            new() { PetId = boncuk.Id, VaccineName = "Kuduz Aşısı", DateAdministered = today.AddMonths(-5), NextDueDate = today.AddMonths(7), Notes = "Elif Çelik'e ait kedinin aşısı.", VeterinarianId = vet1.Id },
            new() { PetId = badem.Id, VaccineName = "Myxomatosis + RHD Aşısı", DateAdministered = today.AddMonths(-9), NextDueDate = today.AddMonths(3), Notes = "Tavşan koruyucu karma aşısı.", VeterinarianId = vet3.Id },
            new() { PetId = limon.Id, VaccineName = "Genel Vitamin & Parazit Kürü", DateAdministered = today.AddMonths(-3), NextDueDate = today.AddMonths(3), Notes = "Koruyucu bakım uygulandı.", VeterinarianId = vet5.Id }
        };

        // Diğer hayvanlar için 2 yıllık aşı kayıtları + bazı gecikmiş dozlar
        var extraPetDefs = new (Pet Pet, string CoreVaccine, int VetId, bool Overdue)[]
        {
            (duman, "Karma Aşı (FVRCP)", vet1.Id, false),
            (tarcin, "Köpek Karma Aşısı (DHPPi-L)", vet2.Id, true),
            (pasa, "Köpek Karma Aşısı (DHPPi-L)", vet4.Id, false),
            (mia, "Karma Aşı (FVRCP)", vet1.Id, false),
            (ares, "Köpek Karma Aşısı (DHPPi-L)", vet2.Id, true),
            (zeytin, "Karma Aşı (FVRCP)", vet1.Id, false),
            (maya, "Karma Aşı (FVRCP)", vet1.Id, true),
            (cakil, "Köpek Karma Aşısı (DHPPi-L)", vet4.Id, false),
            (kopuk, "Myxomatosis + RHD Aşısı", vet3.Id, false),
            (ruzgar, "Köpek Karma Aşısı (DHPPi-L)", vet2.Id, false),
            (hera, "Karma Aşı (FVRCP)", vet1.Id, false),
            (sans, "Köpek Karma Aşısı (DHPPi-L)", vet4.Id, true),
            (pofuduk, "Karma Aşı (FVRCP)", vet1.Id, false),
            (mars, "Karma Aşı (FVRCP)", vet1.Id, false),
            (findik, "Myxomatosis + RHD Aşısı", vet5.Id, false),
            (bulut, "Köpek Karma Aşısı (DHPPi-L)", vet4.Id, false)
        };

        foreach (var (pet, coreVac, vetId, overdue) in extraPetDefs)
        {
            if (pet.BirthDate < today.AddYears(-1).AddMonths(-6))
            {
                vaccinations.Add(new VaccinationRecord
                {
                    PetId = pet.Id,
                    VaccineName = coreVac,
                    DateAdministered = today.AddMonths(-20 + rng.Next(0, 4)),
                    NextDueDate = today.AddMonths(-8 + rng.Next(0, 4)),
                    Notes = "Önceki yıl dozu tamamlandı.",
                    VeterinarianId = vetId
                });
            }

            if (overdue)
            {
                vaccinations.Add(new VaccinationRecord
                {
                    PetId = pet.Id,
                    VaccineName = coreVac,
                    DateAdministered = today.AddMonths(-13),
                    NextDueDate = today.AddDays(-rng.Next(8, 35)),
                    Notes = "Tekrar dozu gecikmiş; hatırlatma bekliyor.",
                    VeterinarianId = vetId
                });
            }
            else
            {
                vaccinations.Add(new VaccinationRecord
                {
                    PetId = pet.Id,
                    VaccineName = coreVac,
                    DateAdministered = today.AddMonths(-rng.Next(2, 10)),
                    NextDueDate = today.AddDays(rng.Next(15, 240)),
                    Notes = VaccineNotes[rng.Next(VaccineNotes.Length)],
                    VeterinarianId = vetId
                });
            }

            if (pet.Species is "Kedi" or "Köpek")
            {
                vaccinations.Add(new VaccinationRecord
                {
                    PetId = pet.Id,
                    VaccineName = "Kuduz Aşısı",
                    DateAdministered = today.AddMonths(-rng.Next(3, 11)),
                    NextDueDate = today.AddDays(rng.Next(20, 260)),
                    Notes = "Yasal yıllık kuduz aşısı uygulandı.",
                    VeterinarianId = vetId
                });
            }
            else
            {
                vaccinations.Add(new VaccinationRecord
                {
                    PetId = pet.Id,
                    VaccineName = "İç-Dış Parazit Kürü",
                    DateAdministered = today.AddMonths(-rng.Next(1, 5)),
                    NextDueDate = null,
                    Notes = "Tek doz koruyucu uygulama.",
                    VeterinarianId = vetId
                });
            }
        }

        context.VaccinationRecords.AddRange(vaccinations);
        await context.SaveChangesAsync();

        // 10. 2 Yıllık Çakışmasız Randevu Geçmişi (~115 randevu)
        var appointments = new List<Appointment>();
        var vetBusySlots = new Dictionary<int, List<(DateTime Start, DateTime End)>>();
        var petBusySlots = new Dictionary<int, List<(DateTime Start, DateTime End)>>();

        bool CanBook(int vetId, int petId, DateTime start, DateTime end)
        {
            if (vetBusySlots.TryGetValue(vetId, out var vList) && vList.Any(x => start < x.End && end > x.Start))
                return false;
            if (petBusySlots.TryGetValue(petId, out var pList) && pList.Any(x => start < x.End && end > x.Start))
                return false;
            return true;
        }

        void RecordSlot(Appointment appt)
        {
            appointments.Add(appt);
            if (!vetBusySlots.ContainsKey(appt.VeterinarianId)) vetBusySlots[appt.VeterinarianId] = [];
            if (!petBusySlots.ContainsKey(appt.PetId)) petBusySlots[appt.PetId] = [];
            if (appt.Status is AppointmentStatus.Pending or AppointmentStatus.Approved or AppointmentStatus.Completed)
            {
                vetBusySlots[appt.VeterinarianId].Add((appt.StartDateTime, appt.EndDateTime));
                petBusySlots[appt.PetId].Add((appt.StartDateTime, appt.EndDateTime));
            }
        }

        // Önce sabit demo randevuları (Pamuk & Karabaş — sunumda kolay bulunması için)
        var pastDay = FindPrevWorkday(DateTime.Today.AddDays(-5));
        var nextWorkday = FindNextWorkday(DateTime.Today.AddDays(2));

        RecordSlot(new Appointment
        {
            PetId = pamuk.Id, VeterinarianId = vet1.Id, ServiceId = srvMuayene1.Id,
            StartDateTime = pastDay.AddHours(11),
            EndDateTime = pastDay.AddHours(11).AddMinutes(srvMuayene1.DurationMinutes),
            DurationMinutes = srvMuayene1.DurationMinutes, Fee = srvMuayene1.Price,
            Status = AppointmentStatus.Completed,
            ExaminationNote = "Ateş normal (38.4°C), kalp ve akciğer dinlemesi temiz. Karma aşı zamanı yaklaşıyor.",
            CreatedAt = DateTime.SpecifyKind(pastDay.AddDays(-3).AddHours(10), DateTimeKind.Utc)
        });
        RecordSlot(new Appointment
        {
            PetId = karabas.Id, VeterinarianId = vet2.Id, ServiceId = srvMuayene1.Id,
            StartDateTime = nextWorkday.AddHours(14),
            EndDateTime = nextWorkday.AddHours(14).AddMinutes(srvMuayene1.DurationMinutes),
            DurationMinutes = srvMuayene1.DurationMinutes, Fee = srvMuayene1.Price,
            Status = AppointmentStatus.Approved,
            CreatedAt = DateTime.UtcNow.AddDays(-2)
        });
        RecordSlot(new Appointment
        {
            PetId = pamuk.Id, VeterinarianId = vet1.Id, ServiceId = srvKarmaAsi1.Id,
            StartDateTime = nextWorkday.AddHours(10),
            EndDateTime = nextWorkday.AddHours(10).AddMinutes(srvKarmaAsi1.DurationMinutes),
            DurationMinutes = srvKarmaAsi1.DurationMinutes, Fee = srvKarmaAsi1.Price,
            Status = AppointmentStatus.Pending,
            CreatedAt = DateTime.UtcNow.AddDays(-1)
        });

        // Geçmiş 22 ay için her aya 4-5 randevu dağıt (~96 geçmiş randevu)
        var vetServicePairs = allVets
            .SelectMany(v => v.Services.Select(vs => (Vet: v, Service: allServices.First(s => s.Id == vs.ServiceId))))
            .ToList();

        for (int monthOffset = 22; monthOffset >= 1; monthOffset--)
        {
            int countInMonth = monthOffset <= 6 ? 5 : 4;
            var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-monthOffset);
            int daysInMonth = DateTime.DaysInMonth(monthStart.Year, monthStart.Month);

            for (int k = 0; k < countInMonth; k++)
            {
                var candidateDay = monthStart.AddDays(Math.Min(daysInMonth - 1, 2 + k * 5 + rng.Next(0, 3)));
                if (candidateDay >= DateTime.Today.AddDays(-1)) continue;
                while (candidateDay.DayOfWeek == DayOfWeek.Sunday) candidateDay = candidateDay.AddDays(1);
                if (candidateDay >= DateTime.Today) continue;

                var pet = allPets[rng.Next(allPets.Length)];
                var pair = vetServicePairs[rng.Next(vetServicePairs.Count)];
                var hour = 10 + rng.Next(0, 5);
                var minute = rng.Next(0, 2) * 30;
                var start = DateTime.SpecifyKind(candidateDay.AddHours(hour).AddMinutes(minute), DateTimeKind.Unspecified);
                var end = start.AddMinutes(pair.Service.DurationMinutes);

                // Klinik ve hekim çalışma sınırlarını koru
                if (end.TimeOfDay > new TimeSpan(16, 0, 0) || !CanBook(pair.Vet.Id, pet.Id, start, end))
                    continue;

                var roll = rng.Next(100);
                var status = roll < 82 ? AppointmentStatus.Completed
                    : roll < 92 ? AppointmentStatus.Rejected
                    : AppointmentStatus.Cancelled;

                RecordSlot(new Appointment
                {
                    PetId = pet.Id,
                    VeterinarianId = pair.Vet.Id,
                    ServiceId = pair.Service.Id,
                    StartDateTime = start,
                    EndDateTime = end,
                    DurationMinutes = pair.Service.DurationMinutes,
                    Fee = pair.Service.Price,
                    Status = status,
                    ExaminationNote = status == AppointmentStatus.Completed ? PickNote(pair.Service.Name, rng) : null,
                    RejectionReason = status == AppointmentStatus.Rejected ? RejectionReasons[rng.Next(RejectionReasons.Length)] : null,
                    CreatedAt = DateTime.SpecifyKind(start.AddDays(-rng.Next(2, 7)), DateTimeKind.Utc)
                });
            }
        }

        // Bu ayın geçmiş günleri için 6 randevu ("Bu Ay" ve "Son 30 Gün" raporları zengin görünsün)
        for (int i = 0; i < 6; i++)
        {
            var d = FindPrevWorkday(DateTime.Today.AddDays(-1 - i * 2));
            var pet = allPets[rng.Next(allPets.Length)];
            var pair = vetServicePairs[rng.Next(vetServicePairs.Count)];
            var start = DateTime.SpecifyKind(d.AddHours(10 + (i % 4)).AddMinutes((i % 2) * 30), DateTimeKind.Unspecified);
            var end = start.AddMinutes(pair.Service.DurationMinutes);
            if (!CanBook(pair.Vet.Id, pet.Id, start, end)) continue;

            RecordSlot(new Appointment
            {
                PetId = pet.Id,
                VeterinarianId = pair.Vet.Id,
                ServiceId = pair.Service.Id,
                StartDateTime = start,
                EndDateTime = end,
                DurationMinutes = pair.Service.DurationMinutes,
                Fee = pair.Service.Price,
                Status = AppointmentStatus.Completed,
                ExaminationNote = PickNote(pair.Service.Name, rng),
                CreatedAt = DateTime.SpecifyKind(start.AddDays(-2), DateTimeKind.Utc)
            });
        }

        // Gelecek 12 gün için onaylı ve onay bekleyen randevular (~15 randevu)
        for (int f = 1; f <= 12; f++)
        {
            var futureDay = FindNextWorkday(DateTime.Today.AddDays(f));
            var pair = vetServicePairs[(f * 3) % vetServicePairs.Count];
            var pet = allPets[(f * 5) % allPets.Length];
            var start = DateTime.SpecifyKind(futureDay.AddHours(11 + (f % 4)), DateTimeKind.Unspecified);
            var end = start.AddMinutes(pair.Service.DurationMinutes);
            if (end.TimeOfDay > new TimeSpan(16, 0, 0) || !CanBook(pair.Vet.Id, pet.Id, start, end)) continue;

            RecordSlot(new Appointment
            {
                PetId = pet.Id,
                VeterinarianId = pair.Vet.Id,
                ServiceId = pair.Service.Id,
                StartDateTime = start,
                EndDateTime = end,
                DurationMinutes = pair.Service.DurationMinutes,
                Fee = pair.Service.Price,
                Status = f % 2 == 0 ? AppointmentStatus.Approved : AppointmentStatus.Pending,
                CreatedAt = DateTime.UtcNow.AddDays(-rng.Next(0, 4))
            });
        }

        context.Appointments.AddRange(appointments);
        await context.SaveChangesAsync();
    }

    private static Pet NewPet(string ownerId, string name, string species, string breed, DateOnly birthDate, decimal weightKg, string photoPath, int createdMonthsAgo) => new()
    {
        OwnerId = ownerId,
        Name = name,
        Species = species,
        Breed = breed,
        BirthDate = birthDate,
        WeightKg = weightKg,
        PhotoPath = photoPath,
        CreatedAt = DateTime.UtcNow.AddMonths(-createdMonthsAgo)
    };

    private static string PickNote(string serviceName, Random rng)
    {
        if (serviceName.Contains("Aşı", StringComparison.OrdinalIgnoreCase))
            return VaccineNotes[rng.Next(VaccineNotes.Length)];
        if (serviceName.Contains("Diş", StringComparison.OrdinalIgnoreCase) || serviceName.Contains("Derma", StringComparison.OrdinalIgnoreCase))
            return DentalAndDermaNotes[rng.Next(DentalAndDermaNotes.Length)];
        if (serviceName.Contains("Kısır", StringComparison.OrdinalIgnoreCase))
            return SurgeryNotes[rng.Next(SurgeryNotes.Length)];
        if (serviceName.Contains("Tıraş", StringComparison.OrdinalIgnoreCase))
            return GroomNotes[rng.Next(GroomNotes.Length)];
        return CheckupNotes[rng.Next(CheckupNotes.Length)];
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string fullName,
        string role,
        DateTime createdAtUtc)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                EmailConfirmed = true,
                CreatedAt = DateTime.SpecifyKind(createdAtUtc, DateTimeKind.Utc)
            };
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                var errors = string.Join("; ", result.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Kullanıcı oluşturulamadı ({email}): {errors}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }

        return user;
    }

    private static List<ClinicWorkingHour> BuildDefaultWorkingHours(TimeOnly saturdayClose)
    {
        var list = new List<ClinicWorkingHour>();
        foreach (DayOfWeek day in Enum.GetValues<DayOfWeek>())
        {
            if (day == DayOfWeek.Sunday)
            {
                list.Add(new ClinicWorkingHour
                {
                    DayOfWeek = day,
                    OpenTime = new TimeOnly(0, 0),
                    CloseTime = new TimeOnly(0, 0),
                    IsClosed = true
                });
            }
            else if (day == DayOfWeek.Saturday)
            {
                list.Add(new ClinicWorkingHour
                {
                    DayOfWeek = day,
                    OpenTime = new TimeOnly(9, 0),
                    CloseTime = saturdayClose,
                    IsClosed = false
                });
            }
            else
            {
                list.Add(new ClinicWorkingHour
                {
                    DayOfWeek = day,
                    OpenTime = new TimeOnly(9, 0),
                    CloseTime = new TimeOnly(18, 0),
                    IsClosed = false
                });
            }
        }

        return list;
    }

    private static List<VeterinarianAvailability> BuildVetAvailabilities(TimeOnly start, TimeOnly end)
    {
        var list = new List<VeterinarianAvailability>();
        foreach (DayOfWeek day in Enum.GetValues<DayOfWeek>())
        {
            if (day == DayOfWeek.Sunday)
            {
                continue;
            }

            list.Add(new VeterinarianAvailability
            {
                DayOfWeek = day,
                StartTime = start,
                EndTime = day == DayOfWeek.Saturday && end > new TimeOnly(16, 0) ? new TimeOnly(16, 0) : end,
                IsAvailable = true
            });
        }

        return list;
    }

    private static DateTime FindNextWorkday(DateTime start)
    {
        var dt = start.Date;
        while (dt.DayOfWeek == DayOfWeek.Sunday) dt = dt.AddDays(1);
        return dt;
    }

    private static DateTime FindPrevWorkday(DateTime start)
    {
        var dt = start.Date;
        while (dt.DayOfWeek == DayOfWeek.Sunday) dt = dt.AddDays(-1);
        return dt;
    }
}

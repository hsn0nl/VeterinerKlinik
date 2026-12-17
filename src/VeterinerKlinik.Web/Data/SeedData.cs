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

    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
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
        var adminUser = await EnsureUserAsync(
            userManager,
            "b231210011@sakarya.edu.tr",
            "sau",
            "Hasan Önal (Admin)",
            RoleAdmin);

        // Eğer ilk kurulum verileri zaten varsa tekrar ekleme
        if (await context.Clinics.AnyAsync())
        {
            return;
        }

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

        context.Services.AddRange(srvMuayene1, srvKarmaAsi1, srvKuduz1, srvKisirlastirma1, srvTiras1, srvMuayene2, srvDis2, srvDerma2);
        await context.SaveChangesAsync();

        // 6. Veteriner Hekim Kullanıcıları ve Profilleri
        var vetUser1 = await EnsureUserAsync(userManager, "vet.ayse@patidostu.local", "Vet123!", "Ayşe Demir", RoleVeteriner);
        var vetUser2 = await EnsureUserAsync(userManager, "vet.mehmet@patidostu.local", "Vet123!", "Mehmet Kaya", RoleVeteriner);
        var vetUser3 = await EnsureUserAsync(userManager, "vet.zeynep@patidostu.local", "Vet123!", "Zeynep Arslan", RoleVeteriner);

        var vet1 = new Veterinarian
        {
            UserId = vetUser1.Id,
            ClinicId = clinic1.Id,
            Title = "Uzm. Vet. Hek.",
            Bio = "10 yıllık küçük hayvan iç hastalıkları ve aşılama deneyimi.",
            IsActive = true,
            Specializations =
            [
                new VeterinarianSpecialization { SpecializationId = specKucuk.Id },
                new VeterinarianSpecialization { SpecializationId = specDermatoloji.Id }
            ],
            Services =
            [
                new VeterinarianService { ServiceId = srvMuayene1.Id },
                new VeterinarianService { ServiceId = srvKarmaAsi1.Id },
                new VeterinarianService { ServiceId = srvKuduz1.Id },
                new VeterinarianService { ServiceId = srvTiras1.Id }
            ],
            Availabilities = BuildVetAvailabilities(new TimeOnly(9, 0), new TimeOnly(17, 0))
        };

        var vet2 = new Veterinarian
        {
            UserId = vetUser2.Id,
            ClinicId = clinic1.Id,
            Title = "Vet. Hek.",
            Bio = "Yumuşak doku cerrahisi ve ortopedi uzmanı.",
            IsActive = true,
            Specializations =
            [
                new VeterinarianSpecialization { SpecializationId = specCerrahi.Id },
                new VeterinarianSpecialization { SpecializationId = specKucuk.Id }
            ],
            Services =
            [
                new VeterinarianService { ServiceId = srvMuayene1.Id },
                new VeterinarianService { ServiceId = srvKisirlastirma1.Id },
                new VeterinarianService { ServiceId = srvKarmaAsi1.Id }
            ],
            Availabilities = BuildVetAvailabilities(new TimeOnly(10, 0), new TimeOnly(18, 0))
        };

        var vet3 = new Veterinarian
        {
            UserId = vetUser3.Id,
            ClinicId = clinic2.Id,
            Title = "Uzm. Vet. Hek.",
            Bio = "Egzotik hayvanlar, dermatoloji ve diş sağlığı alanında uzman.",
            IsActive = true,
            Specializations =
            [
                new VeterinarianSpecialization { SpecializationId = specEgzotik.Id },
                new VeterinarianSpecialization { SpecializationId = specDis.Id },
                new VeterinarianSpecialization { SpecializationId = specDermatoloji.Id }
            ],
            Services =
            [
                new VeterinarianService { ServiceId = srvMuayene2.Id },
                new VeterinarianService { ServiceId = srvDis2.Id },
                new VeterinarianService { ServiceId = srvDerma2.Id }
            ],
            Availabilities = BuildVetAvailabilities(new TimeOnly(9, 30), new TimeOnly(16, 0))
        };

        context.Veterinarians.AddRange(vet1, vet2, vet3);
        await context.SaveChangesAsync();

        // 7. Örnek Üyeler (Hayvan Sahipleri)
        var member1 = await EnsureUserAsync(userManager, "uye@patidostu.local", "Uye123!", "Ahmet Yılmaz", RoleUye);
        var member2 = await EnsureUserAsync(userManager, "uye2@patidostu.local", "Uye123!", "Elif Çelik", RoleUye);

        var today = DateOnly.FromDateTime(DateTime.Today);

        var pamuk = new Pet
        {
            OwnerId = member1.Id,
            Name = "Pamuk",
            Species = "Kedi",
            Breed = "British Shorthair",
            BirthDate = today.AddYears(-2).AddMonths(-3),
            WeightKg = 4.2m
        };

        var karabas = new Pet
        {
            OwnerId = member1.Id,
            Name = "Karabaş",
            Species = "Köpek",
            Breed = "Golden Retriever",
            BirthDate = today.AddYears(-3).AddMonths(-6),
            WeightKg = 28.5m
        };

        var boncuk = new Pet
        {
            OwnerId = member2.Id,
            Name = "Boncuk",
            Species = "Kedi",
            Breed = "Tekir",
            BirthDate = today.AddYears(-1).AddMonths(-5),
            WeightKg = 3.6m
        };

        context.Pets.AddRange(pamuk, karabas, boncuk);
        await context.SaveChangesAsync();

        // 8. Aşı Kayıtları
        context.VaccinationRecords.AddRange(
            new VaccinationRecord
            {
                PetId = pamuk.Id,
                VaccineName = "Karma Aşı (FVRCP)",
                DateAdministered = today.AddMonths(-11),
                NextDueDate = today.AddDays(21),
                Notes = "İlk yıllık doz sorunsuz tamamlandı.",
                VeterinarianId = vet1.Id
            },
            new VaccinationRecord
            {
                PetId = pamuk.Id,
                VaccineName = "Kuduz Aşısı",
                DateAdministered = today.AddMonths(-10),
                NextDueDate = today.AddDays(55),
                Notes = "Yıllık tekrar dozu planlandı.",
                VeterinarianId = vet1.Id
            },
            new VaccinationRecord
            {
                PetId = pamuk.Id,
                VaccineName = "İç-Dış Parazit Uygulaması",
                DateAdministered = today.AddMonths(-2),
                NextDueDate = today.AddDays(10),
                Notes = "3 aylık periyodik koruma.",
                VeterinarianId = vet1.Id
            },
            new VaccinationRecord
            {
                PetId = karabas.Id,
                VaccineName = "Köpek Karma Aşısı (DHPPi-L)",
                DateAdministered = today.AddMonths(-6),
                NextDueDate = today.AddMonths(6),
                Notes = "Genel durumu gayet iyi.",
                VeterinarianId = vet2.Id
            },
            new VaccinationRecord
            {
                PetId = boncuk.Id,
                VaccineName = "Kuduz Aşısı",
                DateAdministered = today.AddMonths(-5),
                NextDueDate = today.AddMonths(7),
                Notes = "Elif Çelik'e ait kedinin aşısı.",
                VeterinarianId = vet1.Id
            }
        );
        await context.SaveChangesAsync();

        // 9. Örnek Randevular (Geçmiş tamamlanmış + gelecek onaylı/bekleyen)
        var pastDay = DateTime.Today.AddDays(-5);
        var nextWorkday = FindNextWorkday(DateTime.Today.AddDays(2));

        context.Appointments.AddRange(
            new Appointment
            {
                PetId = pamuk.Id,
                VeterinarianId = vet1.Id,
                ServiceId = srvMuayene1.Id,
                StartDateTime = pastDay.AddHours(11),
                EndDateTime = pastDay.AddHours(11).AddMinutes(srvMuayene1.DurationMinutes),
                DurationMinutes = srvMuayene1.DurationMinutes,
                Fee = srvMuayene1.Price,
                Status = AppointmentStatus.Completed,
                ExaminationNote = "Ateş normal (38.4°C), kalp ve akciğer dinlemesi temiz. Karma aşı zamanı yaklaşıyor."
            },
            new Appointment
            {
                PetId = karabas.Id,
                VeterinarianId = vet2.Id,
                ServiceId = srvMuayene1.Id,
                StartDateTime = nextWorkday.AddHours(14),
                EndDateTime = nextWorkday.AddHours(14).AddMinutes(srvMuayene1.DurationMinutes),
                DurationMinutes = srvMuayene1.DurationMinutes,
                Fee = srvMuayene1.Price,
                Status = AppointmentStatus.Approved
            },
            new Appointment
            {
                PetId = pamuk.Id,
                VeterinarianId = vet1.Id,
                ServiceId = srvKarmaAsi1.Id,
                StartDateTime = nextWorkday.AddHours(10),
                EndDateTime = nextWorkday.AddHours(10).AddMinutes(srvKarmaAsi1.DurationMinutes),
                DurationMinutes = srvKarmaAsi1.DurationMinutes,
                Fee = srvKarmaAsi1.Price,
                Status = AppointmentStatus.Pending
            }
        );

        await context.SaveChangesAsync();
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string fullName,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                EmailConfirmed = true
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
        while (dt.DayOfWeek == DayOfWeek.Sunday)
        {
            dt = dt.AddDays(1);
        }
        return dt;
    }
}

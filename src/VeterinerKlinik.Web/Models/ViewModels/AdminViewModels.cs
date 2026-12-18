using System.ComponentModel.DataAnnotations;
using VeterinerKlinik.Web.Models.Dtos;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Services.Common;

namespace VeterinerKlinik.Web.Models.ViewModels;

public class HomeViewModel
{
    public List<ClinicDto> Clinics { get; set; } = [];
    public List<VeterinarianDto> FeaturedVeterinarians { get; set; } = [];
    public List<ServiceDto> Services { get; set; } = [];
}

public class AdminDashboardViewModel
{
    public int ClinicCount { get; set; }
    public int VeterinarianCount { get; set; }
    public int PetCount { get; set; }
    public int PendingAppointmentCount { get; set; }
    public int TotalAppointmentCount { get; set; }
    public decimal TotalRevenue { get; set; }
    public List<AppointmentDto> RecentAppointments { get; set; } = [];
}

public class ClinicWorkingHourEditItem
{
    public DayOfWeek DayOfWeek { get; set; }
    public string DayName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Açılış saati zorunludur.")]
    public TimeOnly OpenTime { get; set; }

    [Required(ErrorMessage = "Kapanış saati zorunludur.")]
    public TimeOnly CloseTime { get; set; }

    public bool IsClosed { get; set; }
}

public class ClinicWorkingHoursEditViewModel
{
    public int ClinicId { get; set; }
    public string ClinicName { get; set; } = string.Empty;
    public List<ClinicWorkingHourEditItem> Hours { get; set; } = [];
}

public class VeterinarianCreateViewModel
{
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [MaxLength(120)]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-posta (Giriş Hesabı)")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Şifre en az 6 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Display(Name = "Görev Yaptığı Klinik")]
    public int ClinicId { get; set; }

    [Required(ErrorMessage = "Ünvan zorunludur.")]
    [MaxLength(60)]
    [Display(Name = "Ünvan")]
    public string Title { get; set; } = "Vet. Hek.";

    [MaxLength(1000)]
    [Display(Name = "Özgeçmiş / Açıklama")]
    public string? Bio { get; set; }

    [Display(Name = "Uzmanlık Alanları")]
    public List<int> SelectedSpecializationIds { get; set; } = [];

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SelectedServiceIds { get; set; } = [];
}

public class VeterinarianEditViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [MaxLength(120)]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Display(Name = "Görev Yaptığı Klinik")]
    public int ClinicId { get; set; }

    [Required(ErrorMessage = "Ünvan zorunludur.")]
    [MaxLength(60)]
    [Display(Name = "Ünvan")]
    public string Title { get; set; } = "Vet. Hek.";

    [MaxLength(1000)]
    [Display(Name = "Özgeçmiş / Açıklama")]
    public string? Bio { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Uzmanlık Alanları")]
    public List<int> SelectedSpecializationIds { get; set; } = [];

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SelectedServiceIds { get; set; } = [];
}

public class AvailabilityFormViewModel
{
    public int VeterinarianId { get; set; }
    public string VeterinarianName { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; } = DayOfWeek.Monday;

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly StartTime { get; set; } = new(9, 0);

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [Display(Name = "Bitiş Saati")]
    public TimeOnly EndTime { get; set; } = new(17, 0);
}

public class VetPanelDashboardViewModel
{
    public VeterinarianDto Veterinarian { get; set; } = null!;
    public PagedResult<AppointmentDto> Appointments { get; set; } = new();
    public AppointmentStatus? StatusFilter { get; set; }
    public string? SearchTerm { get; set; }
}

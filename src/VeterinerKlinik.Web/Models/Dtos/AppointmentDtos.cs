using System.ComponentModel.DataAnnotations;
using VeterinerKlinik.Web.Models.Enums;

namespace VeterinerKlinik.Web.Models.Dtos;

public class CreateAppointmentRequest
{
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    public int ServiceId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Tarih ve saat zorunludur.")]
    public DateTime StartDateTime { get; set; }
}

public class AppointmentDto
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string OwnerId { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public int VeterinarianId { get; set; }
    public string VeterinarianName { get; set; } = string.Empty;
    public int ClinicId { get; set; }
    public string ClinicName { get; set; } = string.Empty;
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public DateTime StartDateTime { get; set; }
    public DateTime EndDateTime { get; set; }
    public int DurationMinutes { get; set; }
    public decimal Fee { get; set; }
    public AppointmentStatus Status { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public string? RejectionReason { get; set; }
    public string? ExaminationNote { get; set; }
    public DateTime CreatedAt { get; set; }
}

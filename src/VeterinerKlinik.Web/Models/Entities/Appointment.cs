using System.ComponentModel.DataAnnotations;
using VeterinerKlinik.Web.Models.Enums;

namespace VeterinerKlinik.Web.Models.Entities;

/// <summary>
/// Hayvan sahibinin aldığı randevu kaydı. Hizmet süresi ve ücreti anlık olarak saklanır.
/// </summary>
public class Appointment
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    public int ServiceId { get; set; }
    public Service? Service { get; set; }

    public DateTime StartDateTime { get; set; }
    public DateTime EndDateTime { get; set; }

    public int DurationMinutes { get; set; }
    public decimal Fee { get; set; }

    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    [MaxLength(500)]
    public string? RejectionReason { get; set; }

    [MaxLength(2000)]
    public string? ExaminationNote { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

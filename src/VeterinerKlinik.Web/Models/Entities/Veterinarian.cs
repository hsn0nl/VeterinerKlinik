using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Web.Models.Entities;

/// <summary>
/// Klinikte görev yapan veteriner hekim profili.
/// </summary>
public class Veterinarian
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public int ClinicId { get; set; }
    public Clinic? Clinic { get; set; }

    [MaxLength(60)]
    public string Title { get; set; } = "Vet. Hek.";

    [MaxLength(1000)]
    public string? Bio { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<VeterinarianSpecialization> Specializations { get; set; } = new List<VeterinarianSpecialization>();
    public ICollection<VeterinarianService> Services { get; set; } = new List<VeterinarianService>();
    public ICollection<VeterinarianAvailability> Availabilities { get; set; } = new List<VeterinarianAvailability>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}

using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Web.Models.Entities;

/// <summary>
/// Kliniğin sunduğu muayene, aşı, cerrahi, bakım vb. hizmetler.
/// </summary>
public class Service
{
    public int Id { get; set; }

    public int ClinicId { get; set; }
    public Clinic? Clinic { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    [Range(5, 480, ErrorMessage = "Hizmet süresi 5 ile 480 dakika arasında olmalıdır.")]
    public int DurationMinutes { get; set; } = 30;

    [Range(0, 100000, ErrorMessage = "Ücret 0 veya pozitif olmalıdır.")]
    public decimal Price { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}

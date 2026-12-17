using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Web.Models.Entities;

/// <summary>
/// Evcil hayvana yapılan aşı kayıtları ve sonraki doz tarihleri.
/// </summary>
public class VaccinationRecord
{
    public int Id { get; set; }

    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [MaxLength(120)]
    public string VaccineName { get; set; } = string.Empty;

    public DateOnly DateAdministered { get; set; }
    public DateOnly? NextDueDate { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    public int? VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }
}

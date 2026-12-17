using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Web.Models.Entities;

/// <summary>
/// Veteriner hekim uzmanlık alanı tanımı.
/// </summary>
public class Specialization
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Uzmanlık alanı adı zorunludur.")]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? Description { get; set; }

    public ICollection<VeterinarianSpecialization> VeterinarianSpecializations { get; set; } = new List<VeterinarianSpecialization>();
}

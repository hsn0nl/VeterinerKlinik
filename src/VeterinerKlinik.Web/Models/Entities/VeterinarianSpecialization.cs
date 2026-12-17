namespace VeterinerKlinik.Web.Models.Entities;

/// <summary>
/// Veteriner hekim ile uzmanlık alanı arasındaki çoka-çok ilişki tablosu.
/// </summary>
public class VeterinarianSpecialization
{
    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    public int SpecializationId { get; set; }
    public Specialization? Specialization { get; set; }
}

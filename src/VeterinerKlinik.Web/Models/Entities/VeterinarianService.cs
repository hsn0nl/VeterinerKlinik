namespace VeterinerKlinik.Web.Models.Entities;

/// <summary>
/// Veteriner hekim ile verebildiği hizmetler arasındaki çoka-çok ilişki tablosu.
/// </summary>
public class VeterinarianService
{
    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    public int ServiceId { get; set; }
    public Service? Service { get; set; }
}

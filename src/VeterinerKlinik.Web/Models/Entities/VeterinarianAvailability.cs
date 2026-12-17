namespace VeterinerKlinik.Web.Models.Entities;

/// <summary>
/// Veteriner hekimin haftalık müsaitlik saat aralıklarını tutar.
/// </summary>
public class VeterinarianAvailability
{
    public int Id { get; set; }

    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public bool IsAvailable { get; set; } = true;
}

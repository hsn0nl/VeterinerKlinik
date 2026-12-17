namespace VeterinerKlinik.Web.Models.Entities;

/// <summary>
/// Kliniğin haftanın günlerine göre çalışma saatlerini tutar.
/// </summary>
public class ClinicWorkingHour
{
    public int Id { get; set; }

    public int ClinicId { get; set; }
    public Clinic? Clinic { get; set; }

    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly OpenTime { get; set; }
    public TimeOnly CloseTime { get; set; }
    public bool IsClosed { get; set; }
}

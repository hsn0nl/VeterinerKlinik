namespace VeterinerKlinik.Web.Models.Dtos;

public class VeterinarianAvailabilityDto
{
    public int Id { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public string DayName { get; set; } = string.Empty;
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
    public bool IsAvailable { get; set; }
}

public class VeterinarianDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string DisplayName => $"{Title} {FullName}".Trim();
    public string? Bio { get; set; }
    public int ClinicId { get; set; }
    public string ClinicName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public List<string> Specializations { get; set; } = [];
    public List<ServiceDto> Services { get; set; } = [];
    public List<VeterinarianAvailabilityDto> Availabilities { get; set; } = [];
}

public class TimeSlotDto
{
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
    public string StartDateTimeIso { get; set; } = string.Empty;
}

public class AvailableVetSlotsDto
{
    public int VeterinarianId { get; set; }
    public string VeterinarianName { get; set; } = string.Empty;
    public string ClinicName { get; set; } = string.Empty;
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
    public string Date { get; set; } = string.Empty;
    public List<string> Specializations { get; set; } = [];
    public List<TimeSlotDto> AvailableSlots { get; set; } = [];
}

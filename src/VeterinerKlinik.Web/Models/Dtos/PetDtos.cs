namespace VeterinerKlinik.Web.Models.Dtos;

public class PetDto
{
    public int Id { get; set; }
    public string OwnerId { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public string Breed { get; set; } = string.Empty;
    public DateOnly BirthDate { get; set; }
    public decimal WeightKg { get; set; }
    public string? PhotoPath { get; set; }
}

public class VaccinationDto
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string VaccineName { get; set; } = string.Empty;
    public DateOnly DateAdministered { get; set; }
    public DateOnly? NextDueDate { get; set; }
    public string? Notes { get; set; }
    public int? VeterinarianId { get; set; }
    public string? VeterinarianName { get; set; }
    public bool IsUpcoming => NextDueDate.HasValue && NextDueDate.Value >= DateOnly.FromDateTime(DateTime.Today);
    public bool IsOverdue => NextDueDate.HasValue && NextDueDate.Value < DateOnly.FromDateTime(DateTime.Today);
}

public class PetVaccinationSummaryDto
{
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public string Breed { get; set; } = string.Empty;
    public List<VaccinationDto> PastVaccinations { get; set; } = [];
    public List<VaccinationDto> UpcomingVaccinations { get; set; } = [];
}

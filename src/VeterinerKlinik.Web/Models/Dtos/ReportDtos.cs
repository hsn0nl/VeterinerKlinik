namespace VeterinerKlinik.Web.Models.Dtos;

public class ServiceRevenueItemDto
{
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public string ClinicName { get; set; } = string.Empty;
    public int TotalAppointments { get; set; }
    public int ActiveOrCompletedAppointments { get; set; }
    public int CompletedAppointments { get; set; }
    public decimal TotalRevenue { get; set; }
}

public class ServiceReportResponseDto
{
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public int? ClinicId { get; set; }
    public int GrandTotalAppointments { get; set; }
    public decimal GrandTotalRevenue { get; set; }
    public List<ServiceRevenueItemDto> Items { get; set; } = [];
}

public class AdminDashboardSummaryDto
{
    public int ClinicCount { get; set; }
    public int VeterinarianCount { get; set; }
    public int PetCount { get; set; }
    public int PendingAppointmentCount { get; set; }
    public int TotalAppointmentCount { get; set; }
    public decimal TotalRevenue { get; set; }
    public List<AppointmentDto> RecentAppointments { get; set; } = [];
}

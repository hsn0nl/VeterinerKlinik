using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Dtos;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Services.Common;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Services.Implementations;

public class ReportService : IReportService
{
    private readonly ApplicationDbContext _context;

    public ReportService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceResult<ServiceReportResponseDto>> GetServiceRevenueReportAsync(
        DateOnly? startDate,
        DateOnly? endDate,
        int? clinicId)
    {
        if (startDate.HasValue && endDate.HasValue && endDate.Value < startDate.Value)
        {
            return ServiceResult<ServiceReportResponseDto>.Fail(
                ServiceErrorCode.ValidationError,
                "Bitiş tarihi başlangıç tarihinden önce olamaz.");
        }

        var query = _context.Appointments
            .AsNoTracking()
            .AsQueryable();

        if (startDate.HasValue)
        {
            var startDt = startDate.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartDateTime >= startDt);
        }

        if (endDate.HasValue)
        {
            var endDt = endDate.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartDateTime < endDt);
        }

        if (clinicId.HasValue)
        {
            query = query.Where(a => a.Service != null && a.Service.ClinicId == clinicId.Value);
        }

        var grouped = await query
            .Where(a => a.Service != null)
            .GroupBy(a => new
            {
                a.ServiceId,
                ServiceName = a.Service!.Name,
                ClinicName = a.Service.Clinic != null ? a.Service.Clinic.Name : string.Empty
            })
            .Select(g => new ServiceRevenueItemDto
            {
                ServiceId = g.Key.ServiceId,
                ServiceName = g.Key.ServiceName,
                ClinicName = g.Key.ClinicName,
                TotalAppointments = g.Count(),
                ActiveOrCompletedAppointments = g.Count(x => x.Status == AppointmentStatus.Approved || x.Status == AppointmentStatus.Completed),
                CompletedAppointments = g.Count(x => x.Status == AppointmentStatus.Completed),
                TotalRevenue = g.Where(x => x.Status == AppointmentStatus.Approved || x.Status == AppointmentStatus.Completed)
                                .Sum(x => x.Fee)
            })
            .OrderByDescending(x => x.TotalRevenue)
            .ThenByDescending(x => x.TotalAppointments)
            .ToListAsync();

        var response = new ServiceReportResponseDto
        {
            StartDate = startDate,
            EndDate = endDate,
            ClinicId = clinicId,
            GrandTotalAppointments = grouped.Sum(x => x.TotalAppointments),
            GrandTotalRevenue = grouped.Sum(x => x.TotalRevenue),
            Items = grouped
        };

        return ServiceResult<ServiceReportResponseDto>.Ok(response);
    }

    public async Task<AdminDashboardSummaryDto> GetAdminDashboardSummaryAsync(int recentCount = 8)
    {
        var clinicCount = await _context.Clinics.AsNoTracking().CountAsync();
        var vetCount = await _context.Veterinarians.AsNoTracking().CountAsync();
        var petCount = await _context.Pets.AsNoTracking().CountAsync();

        var stats = await _context.Appointments
            .AsNoTracking()
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Total = g.Count(),
                Pending = g.Count(a => a.Status == AppointmentStatus.Pending),
                Revenue = g.Where(a => a.Status == AppointmentStatus.Approved || a.Status == AppointmentStatus.Completed)
                    .Sum(a => a.Fee)
            })
            .FirstOrDefaultAsync();

        var recent = await _context.Appointments
            .AsNoTracking()
            .OrderByDescending(a => a.StartDateTime)
            .Take(recentCount)
            .Select(a => new AppointmentDto
            {
                Id = a.Id,
                PetId = a.PetId,
                PetName = a.Pet != null ? a.Pet.Name : string.Empty,
                OwnerId = a.Pet != null ? a.Pet.OwnerId : string.Empty,
                OwnerName = a.Pet != null && a.Pet.Owner != null ? a.Pet.Owner.FullName : string.Empty,
                VeterinarianId = a.VeterinarianId,
                VeterinarianName = a.Veterinarian != null
                    ? (a.Veterinarian.Title + " " + (a.Veterinarian.User != null ? a.Veterinarian.User.FullName : string.Empty)).Trim()
                    : string.Empty,
                ClinicId = a.Veterinarian != null ? a.Veterinarian.ClinicId : 0,
                ClinicName = a.Veterinarian != null && a.Veterinarian.Clinic != null ? a.Veterinarian.Clinic.Name : string.Empty,
                ServiceId = a.ServiceId,
                ServiceName = a.Service != null ? a.Service.Name : string.Empty,
                StartDateTime = a.StartDateTime,
                EndDateTime = a.EndDateTime,
                DurationMinutes = a.DurationMinutes,
                Fee = a.Fee,
                Status = a.Status,
                CreatedAt = a.CreatedAt
            })
            .ToListAsync();

        foreach (var item in recent)
        {
            item.StatusText = TurkishDisplayHelper.GetStatusText(item.Status);
        }

        return new AdminDashboardSummaryDto
        {
            ClinicCount = clinicCount,
            VeterinarianCount = vetCount,
            PetCount = petCount,
            TotalAppointmentCount = stats?.Total ?? 0,
            PendingAppointmentCount = stats?.Pending ?? 0,
            TotalRevenue = stats?.Revenue ?? 0m,
            RecentAppointments = recent
        };
    }
}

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
            .Include(a => a.Service).ThenInclude(s => s!.Clinic)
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
}

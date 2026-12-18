using VeterinerKlinik.Web.Models.Dtos;
using VeterinerKlinik.Web.Services.Common;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IReportService
{
    Task<ServiceResult<ServiceReportResponseDto>> GetServiceRevenueReportAsync(DateOnly? startDate, DateOnly? endDate, int? clinicId);
    Task<AdminDashboardSummaryDto> GetAdminDashboardSummaryAsync(int recentCount = 8);
}

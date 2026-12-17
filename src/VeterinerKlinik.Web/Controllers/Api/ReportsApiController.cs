using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers.Api;

[Route("api/reports")]
[Authorize(Policy = "ApiOrCookie", Roles = SeedData.RoleAdmin)]
public class ReportsApiController : ApiControllerBase
{
    private readonly IReportService _reportService;

    public ReportsApiController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("services")]
    public async Task<IActionResult> GetServiceReport(
        [FromQuery] string? startDate,
        [FromQuery] string? endDate,
        [FromQuery] int? clinicId)
    {
        DateOnly? parsedStart = null;
        DateOnly? parsedEnd = null;

        if (!string.IsNullOrWhiteSpace(startDate))
        {
            if (!DateOnly.TryParseExact(startDate.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var s))
            {
                return BadRequest(new { error = "startDate formatı yyyy-MM-dd olmalıdır." });
            }
            parsedStart = s;
        }

        if (!string.IsNullOrWhiteSpace(endDate))
        {
            if (!DateOnly.TryParseExact(endDate.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var e))
            {
                return BadRequest(new { error = "endDate formatı yyyy-MM-dd olmalıdır." });
            }
            parsedEnd = e;
        }

        var result = await _reportService.GetServiceRevenueReportAsync(parsedStart, parsedEnd, clinicId);
        if (!result.Success)
        {
            return FromServiceError(result);
        }

        return Ok(result.Data);
    }
}

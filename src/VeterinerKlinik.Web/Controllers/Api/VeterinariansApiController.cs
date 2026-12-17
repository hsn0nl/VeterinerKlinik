using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers.Api;

[Route("api/veterinarians")]
public class VeterinariansApiController : ApiControllerBase
{
    private readonly IVeterinarianService _veterinarianService;
    private readonly IAppointmentService _appointmentService;

    public VeterinariansApiController(
        IVeterinarianService veterinarianService,
        IAppointmentService appointmentService)
    {
        _veterinarianService = veterinarianService;
        _appointmentService = appointmentService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int? clinicId,
        [FromQuery] int? specializationId,
        [FromQuery] int? serviceId)
    {
        var vets = await _veterinarianService.GetVeterinariansAsync(clinicId, specializationId, serviceId, onlyActive: true);
        return Ok(vets);
    }

    [HttpGet("available")]
    public async Task<IActionResult> GetAvailable(
        [FromQuery] int? serviceId,
        [FromQuery] string? date)
    {
        if (!serviceId.HasValue || serviceId.Value <= 0)
        {
            return BadRequest(new { error = "Geçerli bir serviceId parametresi gereklidir." });
        }

        if (string.IsNullOrWhiteSpace(date)
            || !DateOnly.TryParseExact(date.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
        {
            return BadRequest(new { error = "Tarih formatı yyyy-MM-dd şeklinde olmalıdır (ör. 2026-12-20)." });
        }

        var result = await _appointmentService.GetAvailableSlotsAsync(serviceId.Value, parsedDate);
        if (!result.Success)
        {
            return FromServiceError(result);
        }

        return Ok(result.Data);
    }
}

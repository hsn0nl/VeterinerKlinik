using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Models.Dtos;
using VeterinerKlinik.Web.Security;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers.Api;

[Route("api/appointments")]
[Authorize(Policy = "ApiOrCookie")]
public class AppointmentsApiController : ApiControllerBase
{
    private readonly IAppointmentService _appointmentService;

    public AppointmentsApiController(IAppointmentService appointmentService)
    {
        _appointmentService = appointmentService;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateAppointmentRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var result = await _appointmentService.CreateAppointmentAsync(
            request,
            User.GetUserId(),
            User.IsAdmin());

        if (!result.Success)
        {
            return FromServiceError(result);
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await _appointmentService.GetAppointmentByIdAsync(
            id,
            User.GetUserId(),
            User.IsAdmin(),
            User.IsVeteriner());

        if (!result.Success)
        {
            return FromServiceError(result);
        }

        return Ok(result.Data);
    }
}

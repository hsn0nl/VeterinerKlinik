using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Security;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers.Api;

[Route("api/pets")]
[Authorize(Policy = "ApiOrCookie")]
public class PetsApiController : ApiControllerBase
{
    private readonly IVaccinationService _vaccinationService;

    public PetsApiController(IVaccinationService vaccinationService)
    {
        _vaccinationService = vaccinationService;
    }

    [HttpGet("{petId:int}/vaccinations")]
    public async Task<IActionResult> GetVaccinations(int petId)
    {
        var result = await _vaccinationService.GetPetVaccinationSummaryAsync(
            petId,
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

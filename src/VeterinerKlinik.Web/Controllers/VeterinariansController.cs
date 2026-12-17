using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers;

public class VeterinariansController : Controller
{
    private readonly IVeterinarianService _veterinarianService;
    private readonly IClinicService _clinicService;

    public VeterinariansController(
        IVeterinarianService veterinarianService,
        IClinicService clinicService)
    {
        _veterinarianService = veterinarianService;
        _clinicService = clinicService;
    }

    public async Task<IActionResult> Index(int? clinicId, int? specializationId)
    {
        ViewBag.Clinics = await _clinicService.GetAllClinicsAsync(onlyActive: true);
        ViewBag.Specializations = await _veterinarianService.GetSpecializationsAsync();
        ViewBag.SelectedClinicId = clinicId;
        ViewBag.SelectedSpecializationId = specializationId;

        var vets = await _veterinarianService.GetVeterinariansAsync(clinicId, specializationId, onlyActive: true);
        return View(vets);
    }
}

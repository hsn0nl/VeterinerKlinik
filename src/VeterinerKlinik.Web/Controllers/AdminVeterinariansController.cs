using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Security;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers;

[Authorize(Roles = SeedData.RoleAdmin)]
public class AdminVeterinariansController : MvcControllerBase
{
    private readonly IVeterinarianService _veterinarianService;
    private readonly IClinicService _clinicService;
    private readonly IServiceCatalogService _serviceCatalogService;

    public AdminVeterinariansController(
        IVeterinarianService veterinarianService,
        IClinicService clinicService,
        IServiceCatalogService serviceCatalogService)
    {
        _veterinarianService = veterinarianService;
        _clinicService = clinicService;
        _serviceCatalogService = serviceCatalogService;
    }

    public async Task<IActionResult> Index()
    {
        var vets = await _veterinarianService.GetVeterinariansAsync(onlyActive: false);
        return View(vets);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await PopulateOptionsAsync();
        return View(new VeterinarianCreateViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinarianCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateOptionsAsync();
            return View(model);
        }

        var result = await _veterinarianService.CreateVeterinarianAsync(
            model.FullName,
            model.Email,
            model.Password,
            model.ClinicId,
            model.Title,
            model.Bio,
            model.SelectedSpecializationIds,
            model.SelectedServiceIds);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Veteriner hekim oluşturulamadı.");
            await PopulateOptionsAsync();
            return View(model);
        }

        SetTempSuccess("Veteriner hekim hesabı ve profili oluşturuldu.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var vet = await _veterinarianService.GetVeterinarianByIdAsync(id);
        if (vet is null)
        {
            return NotFound();
        }

        await PopulateOptionsAsync();
        var specs = await _veterinarianService.GetSpecializationsAsync();

        return View(new VeterinarianEditViewModel
        {
            Id = vet.Id,
            FullName = vet.FullName,
            ClinicId = vet.ClinicId,
            Title = vet.Title,
            Bio = vet.Bio,
            IsActive = vet.IsActive,
            SelectedSpecializationIds = specs.Where(s => vet.Specializations.Contains(s.Name)).Select(s => s.Id).ToList(),
            SelectedServiceIds = vet.Services.Select(s => s.Id).ToList()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinarianEditViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            await PopulateOptionsAsync();
            return View(model);
        }

        var result = await _veterinarianService.UpdateVeterinarianAsync(
            id,
            model.FullName,
            model.ClinicId,
            model.Title,
            model.Bio,
            model.IsActive,
            model.SelectedSpecializationIds,
            model.SelectedServiceIds);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Güncelleme başarısız.");
            await PopulateOptionsAsync();
            return View(model);
        }

        SetTempSuccess("Veteriner hekim bilgileri güncellendi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _veterinarianService.DeleteVeterinarianAsync(id);
        if (!result.Success)
        {
            SetTempError(result.ErrorMessage ?? "Veteriner hekim silinemedi.");
        }
        else
        {
            SetTempSuccess("Veteriner hekim silindi.");
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Availabilities(int id)
    {
        var vet = await _veterinarianService.GetVeterinarianByIdAsync(id);
        if (vet is null)
        {
            return NotFound();
        }

        var listResult = await _veterinarianService.GetAvailabilitiesAsync(id);
        ViewBag.Availabilities = listResult.Data ?? [];

        return View(new AvailabilityFormViewModel
        {
            VeterinarianId = vet.Id,
            VeterinarianName = vet.DisplayName
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddAvailability(AvailabilityFormViewModel model)
    {
        var result = await _veterinarianService.AddAvailabilityAsync(
            model.VeterinarianId,
            model.DayOfWeek,
            model.StartTime,
            model.EndTime,
            User.GetUserId(),
            isAdmin: true);

        if (!result.Success)
        {
            SetTempError(result.ErrorMessage ?? "Müsaitlik saati eklenemedi.");
        }
        else
        {
            SetTempSuccess("Müsaitlik saati eklendi.");
        }

        return RedirectToAction(nameof(Availabilities), new { id = model.VeterinarianId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAvailability(int veterinarianId, int availabilityId)
    {
        var result = await _veterinarianService.DeleteAvailabilityAsync(availabilityId, User.GetUserId(), isAdmin: true);
        if (!result.Success)
        {
            SetTempError(result.ErrorMessage ?? "Silinemedi.");
        }
        else
        {
            SetTempSuccess("Müsaitlik saati silindi.");
        }

        return RedirectToAction(nameof(Availabilities), new { id = veterinarianId });
    }

    private async Task PopulateOptionsAsync()
    {
        ViewBag.Clinics = await _clinicService.GetAllClinicsAsync();
        ViewBag.Specializations = await _veterinarianService.GetSpecializationsAsync();
        ViewBag.Services = await _serviceCatalogService.GetServicesAsync();
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Security;
using VeterinerKlinik.Web.Services.Common;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers;

[Authorize]
public class VaccinationsController : MvcControllerBase
{
    private readonly IVaccinationService _vaccinationService;
    private readonly IPetService _petService;
    private readonly IVeterinarianService _veterinarianService;

    public VaccinationsController(
        IVaccinationService vaccinationService,
        IPetService petService,
        IVeterinarianService veterinarianService)
    {
        _vaccinationService = vaccinationService;
        _petService = petService;
        _veterinarianService = veterinarianService;
    }

    public async Task<IActionResult> Index(int page = 1, string? filter = null, string? search = null)
    {
        var records = await _vaccinationService.GetPagedVaccinationsAsync(
            User.GetUserId(),
            User.IsAdmin(),
            User.IsVeteriner(),
            page: page,
            pageSize: 20,
            filter: filter,
            search: search);
        ViewBag.Filter = filter;
        ViewBag.SearchTerm = search;
        return View(records);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? petId)
    {
        await PopulateSelectListsAsync(petId);
        return View(new VaccinationFormViewModel { PetId = petId ?? 0 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VaccinationFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateSelectListsAsync(model.PetId);
            return View(model);
        }

        var result = await _vaccinationService.CreateVaccinationAsync(
            model.PetId,
            model.VaccineName,
            model.DateAdministered,
            model.NextDueDate,
            model.Notes,
            model.VeterinarianId,
            User.GetUserId(),
            User.IsAdmin(),
            User.IsVeteriner());

        if (!result.Success)
        {
            if (result.ErrorCode == ServiceErrorCode.Forbidden)
            {
                return Forbid();
            }
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Aşı kaydı eklenemedi.");
            await PopulateSelectListsAsync(model.PetId);
            return View(model);
        }

        SetTempSuccess("Aşı kaydı başarıyla eklendi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _vaccinationService.GetVaccinationByIdAsync(id, User.GetUserId(), User.IsAdmin(), User.IsVeteriner());
        if (!result.Success)
        {
            return HandleServiceFailure(result);
        }

        var item = result.Data!;
        await PopulateSelectListsAsync(item.PetId);
        return View(new VaccinationFormViewModel
        {
            Id = item.Id,
            PetId = item.PetId,
            VaccineName = item.VaccineName,
            DateAdministered = item.DateAdministered,
            NextDueDate = item.NextDueDate,
            Notes = item.Notes,
            VeterinarianId = item.VeterinarianId
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VaccinationFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            await PopulateSelectListsAsync(model.PetId);
            return View(model);
        }

        var result = await _vaccinationService.UpdateVaccinationAsync(
            id,
            model.PetId,
            model.VaccineName,
            model.DateAdministered,
            model.NextDueDate,
            model.Notes,
            model.VeterinarianId,
            User.GetUserId(),
            User.IsAdmin(),
            User.IsVeteriner());

        if (!result.Success)
        {
            if (result.ErrorCode is ServiceErrorCode.Forbidden or ServiceErrorCode.NotFound)
            {
                return HandleServiceFailure(result);
            }
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Aşı kaydı güncellenemedi.");
            await PopulateSelectListsAsync(model.PetId);
            return View(model);
        }

        SetTempSuccess("Aşı kaydı güncellendi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _vaccinationService.DeleteVaccinationAsync(id, User.GetUserId(), User.IsAdmin(), User.IsVeteriner());
        if (!result.Success)
        {
            return HandleServiceFailure(result);
        }

        SetTempSuccess("Aşı kaydı silindi.");
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateSelectListsAsync(int? selectedPetId = null)
    {
        ViewBag.Pets = await _petService.GetPetSelectListAsync(
            ownerId: (User.IsAdmin() || User.IsVeteriner()) ? null : User.GetUserId(),
            maxCount: 200,
            includePetId: selectedPetId);

        ViewBag.Veterinarians = await _veterinarianService.GetVeterinariansAsync(onlyActive: true);
    }
}

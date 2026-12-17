using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Security;
using VeterinerKlinik.Web.Services.Common;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers;

[Authorize]
public class PetsController : MvcControllerBase
{
    private readonly IPetService _petService;
    private readonly IVaccinationService _vaccinationService;
    private readonly IAppointmentService _appointmentService;

    public PetsController(
        IPetService petService,
        IVaccinationService vaccinationService,
        IAppointmentService appointmentService)
    {
        _petService = petService;
        _vaccinationService = vaccinationService;
        _appointmentService = appointmentService;
    }

    public async Task<IActionResult> Index()
    {
        var pets = User.IsAdmin()
            ? await _petService.GetAllPetsAsync()
            : await _petService.GetPetsForUserAsync(User.GetUserId());

        return View(pets);
    }

    public async Task<IActionResult> Details(int id)
    {
        var petResult = await _petService.GetPetByIdAsync(id, User.GetUserId(), User.IsAdmin(), User.IsVeteriner());
        if (!petResult.Success)
        {
            return HandleServiceFailure(petResult);
        }

        var vacResult = await _vaccinationService.GetPetVaccinationSummaryAsync(id, User.GetUserId(), User.IsAdmin(), User.IsVeteriner());
        var allAppts = User.IsAdmin()
            ? await _appointmentService.GetAllAppointmentsAsync()
            : User.IsVeteriner()
                ? await _appointmentService.GetAppointmentsForVeterinarianAsync(User.GetUserId())
                : await _appointmentService.GetAppointmentsForMemberAsync(User.GetUserId());

        var vm = new PetDetailsViewModel
        {
            Pet = petResult.Data!,
            VaccinationSummary = vacResult.Data!,
            Appointments = allAppts.Where(a => a.PetId == id).ToList()
        };

        return View(vm);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new PetFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PetFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _petService.CreatePetAsync(
            User.GetUserId(),
            model.Name,
            model.Species,
            model.Breed,
            model.BirthDate,
            model.WeightKg,
            model.Photo);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Kayıt sırasında hata oluştu.");
            return View(model);
        }

        SetTempSuccess($"{result.Data!.Name} başarıyla kaydedildi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _petService.GetPetByIdAsync(id, User.GetUserId(), User.IsAdmin(), isVet: false);
        if (!result.Success)
        {
            return HandleServiceFailure(result);
        }

        var pet = result.Data!;
        return View(new PetFormViewModel
        {
            Id = pet.Id,
            OwnerId = pet.OwnerId,
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            BirthDate = pet.BirthDate,
            WeightKg = pet.WeightKg,
            ExistingPhotoPath = pet.PhotoPath
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PetFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _petService.UpdatePetAsync(
            id,
            model.Name,
            model.Species,
            model.Breed,
            model.BirthDate,
            model.WeightKg,
            model.Photo,
            model.RemovePhoto,
            User.GetUserId(),
            User.IsAdmin());

        if (!result.Success)
        {
            if (result.ErrorCode is ServiceErrorCode.Forbidden or ServiceErrorCode.NotFound)
            {
                return HandleServiceFailure(result);
            }
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Güncelleme başarısız.");
            return View(model);
        }

        SetTempSuccess($"{result.Data!.Name} bilgileri güncellendi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _petService.DeletePetAsync(id, User.GetUserId(), User.IsAdmin());
        if (!result.Success)
        {
            if (result.ErrorCode is ServiceErrorCode.Forbidden or ServiceErrorCode.NotFound)
            {
                return HandleServiceFailure(result);
            }
            SetTempError(result.ErrorMessage ?? "Silme işlemi başarısız.");
            return RedirectToAction(nameof(Index));
        }

        SetTempSuccess("Evcil hayvan kaydı silindi.");
        return RedirectToAction(nameof(Index));
    }
}

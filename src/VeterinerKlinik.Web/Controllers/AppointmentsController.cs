using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Models.Dtos;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Security;
using VeterinerKlinik.Web.Services.Common;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers;

[Authorize]
public class AppointmentsController : MvcControllerBase
{
    private readonly IAppointmentService _appointmentService;
    private readonly IPetService _petService;
    private readonly IServiceCatalogService _serviceCatalogService;
    private readonly IVeterinarianService _veterinarianService;

    public AppointmentsController(
        IAppointmentService appointmentService,
        IPetService petService,
        IServiceCatalogService serviceCatalogService,
        IVeterinarianService veterinarianService)
    {
        _appointmentService = appointmentService;
        _petService = petService;
        _serviceCatalogService = serviceCatalogService;
        _veterinarianService = veterinarianService;
    }

    public async Task<IActionResult> Index()
    {
        var appointments = User.IsAdmin()
            ? await _appointmentService.GetAllAppointmentsAsync()
            : User.IsVeteriner()
                ? await _appointmentService.GetAppointmentsForVeterinarianAsync(User.GetUserId())
                : await _appointmentService.GetAppointmentsForMemberAsync(User.GetUserId());

        return View(appointments);
    }

    public async Task<IActionResult> Details(int id)
    {
        var result = await _appointmentService.GetAppointmentByIdAsync(id, User.GetUserId(), User.IsAdmin(), User.IsVeteriner());
        if (!result.Success)
        {
            return HandleServiceFailure(result);
        }

        return View(result.Data);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? petId, int? serviceId)
    {
        await PopulateSelectListsAsync();
        return View(new AppointmentFormViewModel
        {
            PetId = petId ?? 0,
            ServiceId = serviceId ?? 0,
            AppointmentDate = DateOnly.FromDateTime(DateTime.Today.AddDays(1))
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentFormViewModel model)
    {
        if (!TryBuildDateTime(model.AppointmentDate, model.AppointmentTime, out var startDateTime))
        {
            ModelState.AddModelError(nameof(model.AppointmentTime), "Geçerli bir saat formatı seçiniz (SS:dd).");
        }

        if (!ModelState.IsValid)
        {
            await PopulateSelectListsAsync();
            return View(model);
        }

        var result = await _appointmentService.CreateAppointmentAsync(
            new CreateAppointmentRequest
            {
                PetId = model.PetId,
                ServiceId = model.ServiceId,
                VeterinarianId = model.VeterinarianId,
                StartDateTime = startDateTime
            },
            User.GetUserId(),
            User.IsAdmin());

        if (!result.Success)
        {
            if (result.ErrorCode == ServiceErrorCode.Forbidden)
            {
                return Forbid();
            }
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Randevu oluşturulamadı.");
            await PopulateSelectListsAsync();
            return View(model);
        }

        SetTempSuccess("Randevunuz 'Bekliyor' durumunda oluşturuldu. Veteriner veya yönetici onayı beklenmektedir.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _appointmentService.GetAppointmentByIdAsync(id, User.GetUserId(), User.IsAdmin(), isVet: false);
        if (!result.Success)
        {
            return HandleServiceFailure(result);
        }

        await PopulateSelectListsAsync();
        var item = result.Data!;
        return View(new AppointmentFormViewModel
        {
            Id = item.Id,
            PetId = item.PetId,
            ServiceId = item.ServiceId,
            VeterinarianId = item.VeterinarianId,
            AppointmentDate = DateOnly.FromDateTime(item.StartDateTime),
            AppointmentTime = item.StartDateTime.ToString("HH:mm")
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AppointmentFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!TryBuildDateTime(model.AppointmentDate, model.AppointmentTime, out var startDateTime))
        {
            ModelState.AddModelError(nameof(model.AppointmentTime), "Geçerli bir saat formatı seçiniz (SS:dd).");
        }

        if (!ModelState.IsValid)
        {
            await PopulateSelectListsAsync();
            return View(model);
        }

        var result = await _appointmentService.UpdateAppointmentAsync(
            id,
            new CreateAppointmentRequest
            {
                PetId = model.PetId,
                ServiceId = model.ServiceId,
                VeterinarianId = model.VeterinarianId,
                StartDateTime = startDateTime
            },
            User.GetUserId(),
            User.IsAdmin());

        if (!result.Success)
        {
            if (result.ErrorCode is ServiceErrorCode.Forbidden or ServiceErrorCode.NotFound)
            {
                return HandleServiceFailure(result);
            }
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Randevu güncellenemedi.");
            await PopulateSelectListsAsync();
            return View(model);
        }

        SetTempSuccess("Randevu güncellendi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _appointmentService.DeleteOrCancelAppointmentAsync(id, User.GetUserId(), User.IsAdmin());
        if (!result.Success)
        {
            if (result.ErrorCode is ServiceErrorCode.Forbidden or ServiceErrorCode.NotFound)
            {
                return HandleServiceFailure(result);
            }
            SetTempError(result.ErrorMessage ?? "Randevu iptal edilemedi.");
            return RedirectToAction(nameof(Index));
        }

        SetTempSuccess("Randevu kaydı iptal edildi / silindi.");
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateSelectListsAsync()
    {
        ViewBag.Pets = User.IsAdmin()
            ? await _petService.GetAllPetsAsync()
            : await _petService.GetPetsForUserAsync(User.GetUserId());
        ViewBag.Services = await _serviceCatalogService.GetServicesAsync(onlyActive: true);
        ViewBag.Veterinarians = await _veterinarianService.GetVeterinariansAsync(onlyActive: true);
    }

    private static bool TryBuildDateTime(DateOnly date, string timeText, out DateTime result)
    {
        if (TimeOnly.TryParseExact(timeText?.Trim(), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
        {
            result = date.ToDateTime(time);
            return true;
        }
        result = default;
        return false;
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Security;
using VeterinerKlinik.Web.Services.Common;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers;

[Authorize(Roles = SeedData.RoleVeteriner)]
public class VetPanelController : MvcControllerBase
{
    private readonly IVeterinarianService _veterinarianService;
    private readonly IAppointmentService _appointmentService;

    public VetPanelController(
        IVeterinarianService veterinarianService,
        IAppointmentService appointmentService)
    {
        _veterinarianService = veterinarianService;
        _appointmentService = appointmentService;
    }

    public async Task<IActionResult> Index(int page = 1, AppointmentStatus? status = null, string? search = null)
    {
        var vet = await _veterinarianService.GetVeterinarianByUserIdAsync(User.GetUserId());
        if (vet is null)
        {
            return NotFound("Veteriner hekim profili bulunamadı.");
        }

        var appointments = await _appointmentService.GetPagedAppointmentsAsync(
            page: page,
            pageSize: 20,
            vetUserId: User.GetUserId(),
            status: status,
            search: search);

        return View(new VetPanelDashboardViewModel
        {
            Veterinarian = vet,
            Appointments = appointments,
            StatusFilter = status,
            SearchTerm = search
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var result = await _appointmentService.ApproveAppointmentAsync(id, User.GetUserId(), isAdmin: false);
        if (!result.Success)
        {
            if (result.ErrorCode is ServiceErrorCode.Forbidden or ServiceErrorCode.NotFound)
            {
                return HandleServiceFailure(result);
            }
            SetTempError(result.ErrorMessage ?? "Onaylama işlemi başarısız.");
        }
        else
        {
            SetTempSuccess("Randevu onaylandı.");
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? rejectionReason)
    {
        var result = await _appointmentService.RejectAppointmentAsync(id, rejectionReason, User.GetUserId(), isAdmin: false);
        if (!result.Success)
        {
            if (result.ErrorCode is ServiceErrorCode.Forbidden or ServiceErrorCode.NotFound)
            {
                return HandleServiceFailure(result);
            }
            SetTempError(result.ErrorMessage ?? "Reddetme işlemi başarısız.");
        }
        else
        {
            SetTempSuccess("Randevu reddedildi.");
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, string examinationNote)
    {
        var result = await _appointmentService.CompleteAppointmentWithNoteAsync(id, examinationNote, User.GetUserId(), isAdmin: false);
        if (!result.Success)
        {
            if (result.ErrorCode is ServiceErrorCode.Forbidden or ServiceErrorCode.NotFound)
            {
                return HandleServiceFailure(result);
            }
            SetTempError(result.ErrorMessage ?? "Muayene notu kaydedilemedi.");
        }
        else
        {
            SetTempSuccess("Muayene notu kaydedildi ve randevu tamamlandı.");
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Availabilities()
    {
        var vet = await _veterinarianService.GetVeterinarianByUserIdAsync(User.GetUserId());
        if (vet is null)
        {
            return NotFound("Veteriner hekim profili bulunamadı.");
        }

        ViewBag.Availabilities = vet.Availabilities;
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
        var vet = await _veterinarianService.GetVeterinarianByUserIdAsync(User.GetUserId());
        if (vet is null)
        {
            return NotFound();
        }

        var result = await _veterinarianService.AddAvailabilityAsync(
            vet.Id,
            model.DayOfWeek,
            model.StartTime,
            model.EndTime,
            User.GetUserId(),
            isAdmin: false);

        if (!result.Success)
        {
            SetTempError(result.ErrorMessage ?? "Müsaitlik saati eklenemedi.");
        }
        else
        {
            SetTempSuccess("Müsaitlik saat aralığı eklendi.");
        }

        return RedirectToAction(nameof(Availabilities));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAvailability(int availabilityId)
    {
        var result = await _veterinarianService.DeleteAvailabilityAsync(availabilityId, User.GetUserId(), isAdmin: false);
        if (!result.Success)
        {
            return HandleServiceFailure(result);
        }

        SetTempSuccess("Müsaitlik saat aralığı silindi.");
        return RedirectToAction(nameof(Availabilities));
    }
}

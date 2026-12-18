using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Security;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers;

[Authorize(Roles = SeedData.RoleAdmin)]
public class AdminAppointmentsController : MvcControllerBase
{
    private readonly IAppointmentService _appointmentService;

    public AdminAppointmentsController(IAppointmentService appointmentService)
    {
        _appointmentService = appointmentService;
    }

    public async Task<IActionResult> Index(int page = 1, AppointmentStatus? status = null, string? search = null)
    {
        var paged = await _appointmentService.GetPagedAppointmentsAsync(
            page: page,
            pageSize: 20,
            status: status,
            search: search);
        ViewBag.StatusFilter = status;
        ViewBag.SearchTerm = search;
        return View(paged);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var result = await _appointmentService.ApproveAppointmentAsync(id, User.GetUserId(), isAdmin: true);
        if (!result.Success)
        {
            SetTempError(result.ErrorMessage ?? "Onaylanamadı.");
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
        var result = await _appointmentService.RejectAppointmentAsync(id, rejectionReason, User.GetUserId(), isAdmin: true);
        if (!result.Success)
        {
            SetTempError(result.ErrorMessage ?? "Reddedilemedi.");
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
        var result = await _appointmentService.CompleteAppointmentWithNoteAsync(id, examinationNote, User.GetUserId(), isAdmin: true);
        if (!result.Success)
        {
            SetTempError(result.ErrorMessage ?? "Tamamlanamadı.");
        }
        else
        {
            SetTempSuccess("Randevu tamamlandı ve muayene notu kaydedildi.");
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _appointmentService.DeleteOrCancelAppointmentAsync(id, User.GetUserId(), isAdmin: true);
        if (!result.Success)
        {
            SetTempError(result.ErrorMessage ?? "Silinemedi.");
        }
        else
        {
            SetTempSuccess("Randevu silindi.");
        }
        return RedirectToAction(nameof(Index));
    }
}

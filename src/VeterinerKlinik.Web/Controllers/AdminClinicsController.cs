using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Services.Common;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers;

[Authorize(Roles = SeedData.RoleAdmin)]
public class AdminClinicsController : MvcControllerBase
{
    private readonly IClinicService _clinicService;

    public AdminClinicsController(IClinicService clinicService)
    {
        _clinicService = clinicService;
    }

    public async Task<IActionResult> Index()
    {
        var clinics = await _clinicService.GetAllClinicsAsync();
        return View(clinics);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new Clinic { IsActive = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Clinic model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _clinicService.CreateClinicAsync(model);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Klinik oluşturulamadı.");
            return View(model);
        }

        SetTempSuccess("Klinik başarıyla eklendi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var clinic = await _clinicService.GetClinicByIdAsync(id);
        if (clinic is null)
        {
            return NotFound();
        }

        return View(new Clinic
        {
            Id = clinic.Id,
            Name = clinic.Name,
            Address = clinic.Address,
            Phone = clinic.Phone,
            Description = clinic.Description,
            IsActive = clinic.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Clinic model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _clinicService.UpdateClinicAsync(model);
        if (!result.Success)
        {
            if (result.ErrorCode == ServiceErrorCode.NotFound)
            {
                return NotFound();
            }
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Güncelleme başarısız.");
            return View(model);
        }

        SetTempSuccess("Klinik bilgileri güncellendi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _clinicService.DeleteClinicAsync(id);
        if (!result.Success)
        {
            SetTempError(result.ErrorMessage ?? "Klinik silinemedi.");
        }
        else
        {
            SetTempSuccess("Klinik silindi.");
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> WorkingHours(int id)
    {
        var clinic = await _clinicService.GetClinicByIdAsync(id);
        if (clinic is null)
        {
            return NotFound();
        }

        var orderedDays = new[]
        {
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
            DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
        };

        var vm = new ClinicWorkingHoursEditViewModel
        {
            ClinicId = clinic.Id,
            ClinicName = clinic.Name,
            Hours = orderedDays.Select(d =>
            {
                var existing = clinic.WorkingHours.FirstOrDefault(w => w.DayOfWeek == d);
                return new ClinicWorkingHourEditItem
                {
                    DayOfWeek = d,
                    DayName = TurkishDisplayHelper.GetDayName(d),
                    OpenTime = existing is not null && TimeOnly.TryParse(existing.OpenTime, out var o) ? o : new TimeOnly(9, 0),
                    CloseTime = existing is not null && TimeOnly.TryParse(existing.CloseTime, out var c) ? c : new TimeOnly(18, 0),
                    IsClosed = existing?.IsClosed ?? d == DayOfWeek.Sunday
                };
            }).ToList()
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> WorkingHours(ClinicWorkingHoursEditViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var entities = model.Hours.Select(h => new ClinicWorkingHour
        {
            ClinicId = model.ClinicId,
            DayOfWeek = h.DayOfWeek,
            OpenTime = h.OpenTime,
            CloseTime = h.CloseTime,
            IsClosed = h.IsClosed
        }).ToList();

        var result = await _clinicService.UpdateWorkingHoursAsync(model.ClinicId, entities);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Çalışma saatleri güncellenemedi.");
            return View(model);
        }

        SetTempSuccess("Klinik çalışma saatleri güncellendi.");
        return RedirectToAction(nameof(Index));
    }
}

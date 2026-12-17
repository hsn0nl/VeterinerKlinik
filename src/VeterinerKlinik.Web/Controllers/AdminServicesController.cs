using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers;

[Authorize(Roles = SeedData.RoleAdmin)]
public class AdminServicesController : MvcControllerBase
{
    private readonly IServiceCatalogService _serviceCatalogService;
    private readonly IClinicService _clinicService;

    public AdminServicesController(IServiceCatalogService serviceCatalogService, IClinicService clinicService)
    {
        _serviceCatalogService = serviceCatalogService;
        _clinicService = clinicService;
    }

    public async Task<IActionResult> Index(int? clinicId)
    {
        ViewBag.Clinics = await _clinicService.GetAllClinicsAsync();
        ViewBag.SelectedClinicId = clinicId;
        var services = await _serviceCatalogService.GetServicesAsync(clinicId);
        return View(services);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        ViewBag.Clinics = await _clinicService.GetAllClinicsAsync();
        return View(new Service { DurationMinutes = 30, IsActive = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Service model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Clinics = await _clinicService.GetAllClinicsAsync();
            return View(model);
        }

        var result = await _serviceCatalogService.CreateServiceAsync(model);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Hizmet eklenemedi.");
            ViewBag.Clinics = await _clinicService.GetAllClinicsAsync();
            return View(model);
        }

        SetTempSuccess("Hizmet başarıyla eklendi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var service = await _serviceCatalogService.GetServiceByIdAsync(id);
        if (service is null)
        {
            return NotFound();
        }

        ViewBag.Clinics = await _clinicService.GetAllClinicsAsync();
        return View(new Service
        {
            Id = service.Id,
            ClinicId = service.ClinicId,
            Name = service.Name,
            Description = service.Description,
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            IsActive = service.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Service model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Clinics = await _clinicService.GetAllClinicsAsync();
            return View(model);
        }

        var result = await _serviceCatalogService.UpdateServiceAsync(model);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Hizmet güncellenemedi.");
            ViewBag.Clinics = await _clinicService.GetAllClinicsAsync();
            return View(model);
        }

        SetTempSuccess("Hizmet güncellendi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _serviceCatalogService.DeleteServiceAsync(id);
        if (!result.Success)
        {
            SetTempError(result.ErrorMessage ?? "Hizmet silinemedi.");
        }
        else
        {
            SetTempSuccess("Hizmet silindi.");
        }
        return RedirectToAction(nameof(Index));
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers;

[Authorize(Roles = SeedData.RoleAdmin)]
public class AdminSpecializationsController : MvcControllerBase
{
    private readonly IVeterinarianService _veterinarianService;

    public AdminSpecializationsController(IVeterinarianService veterinarianService)
    {
        _veterinarianService = veterinarianService;
    }

    public async Task<IActionResult> Index()
    {
        var list = await _veterinarianService.GetSpecializationsAsync();
        return View(list);
    }

    [HttpGet]
    public IActionResult Create() => View(new Specialization());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Specialization model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _veterinarianService.CreateSpecializationAsync(model);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Uzmanlık eklenemedi.");
            return View(model);
        }

        SetTempSuccess("Uzmanlık alanı eklendi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var item = await _veterinarianService.GetSpecializationByIdAsync(id);
        return item is null ? NotFound() : View(item);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Specialization model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _veterinarianService.UpdateSpecializationAsync(model);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Uzmanlık güncellenemedi.");
            return View(model);
        }

        SetTempSuccess("Uzmanlık alanı güncellendi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _veterinarianService.DeleteSpecializationAsync(id);
        if (!result.Success)
        {
            SetTempError(result.ErrorMessage ?? "Silinemedi.");
        }
        else
        {
            SetTempSuccess("Uzmanlık alanı silindi.");
        }
        return RedirectToAction(nameof(Index));
    }
}

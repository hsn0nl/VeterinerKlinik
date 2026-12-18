using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Models;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers;

public class HomeController : Controller
{
    private readonly IClinicService _clinicService;
    private readonly IVeterinarianService _veterinarianService;
    private readonly IServiceCatalogService _serviceCatalogService;

    public HomeController(
        IClinicService clinicService,
        IVeterinarianService veterinarianService,
        IServiceCatalogService serviceCatalogService)
    {
        _clinicService = clinicService;
        _veterinarianService = veterinarianService;
        _serviceCatalogService = serviceCatalogService;
    }

    public async Task<IActionResult> Index()
    {
        var vm = new HomeViewModel
        {
            Clinics = await _clinicService.GetAllClinicsAsync(onlyActive: true),
            FeaturedVeterinarians = await _veterinarianService.GetVeterinariansAsync(onlyActive: true, take: 6),
            Services = await _serviceCatalogService.GetServicesAsync(onlyActive: true, take: 8)
        };
        return View(vm);
    }

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers;

[Authorize(Roles = SeedData.RoleAdmin)]
public class AdminController : Controller
{
    private readonly IClinicService _clinicService;
    private readonly IVeterinarianService _veterinarianService;
    private readonly IPetService _petService;
    private readonly IAppointmentService _appointmentService;

    public AdminController(
        IClinicService clinicService,
        IVeterinarianService veterinarianService,
        IPetService petService,
        IAppointmentService appointmentService)
    {
        _clinicService = clinicService;
        _veterinarianService = veterinarianService;
        _petService = petService;
        _appointmentService = appointmentService;
    }

    public async Task<IActionResult> Index()
    {
        var clinics = await _clinicService.GetAllClinicsAsync();
        var vets = await _veterinarianService.GetVeterinariansAsync(onlyActive: false);
        var pets = await _petService.GetAllPetsAsync();
        var appointments = await _appointmentService.GetAllAppointmentsAsync();

        var vm = new AdminDashboardViewModel
        {
            ClinicCount = clinics.Count,
            VeterinarianCount = vets.Count,
            PetCount = pets.Count,
            PendingAppointmentCount = appointments.Count(a => a.Status == AppointmentStatus.Pending),
            TotalAppointmentCount = appointments.Count,
            TotalRevenue = appointments
                .Where(a => a.Status is AppointmentStatus.Approved or AppointmentStatus.Completed)
                .Sum(a => a.Fee),
            RecentAppointments = appointments.Take(8).ToList()
        };

        return View(vm);
    }

    public async Task<IActionResult> Reports()
    {
        ViewBag.Clinics = await _clinicService.GetAllClinicsAsync();
        return View();
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers;

[Authorize(Roles = SeedData.RoleAdmin)]
public class AdminController : Controller
{
    private readonly IClinicService _clinicService;
    private readonly IReportService _reportService;

    public AdminController(
        IClinicService clinicService,
        IReportService reportService)
    {
        _clinicService = clinicService;
        _reportService = reportService;
    }

    public async Task<IActionResult> Index()
    {
        var summary = await _reportService.GetAdminDashboardSummaryAsync(recentCount: 8);

        var vm = new AdminDashboardViewModel
        {
            ClinicCount = summary.ClinicCount,
            VeterinarianCount = summary.VeterinarianCount,
            PetCount = summary.PetCount,
            PendingAppointmentCount = summary.PendingAppointmentCount,
            TotalAppointmentCount = summary.TotalAppointmentCount,
            TotalRevenue = summary.TotalRevenue,
            RecentAppointments = summary.RecentAppointments
        };

        return View(vm);
    }

    public async Task<IActionResult> Reports()
    {
        ViewBag.Clinics = await _clinicService.GetAllClinicsAsync();
        var initialReport = await _reportService.GetServiceRevenueReportAsync(null, null, null);
        ViewBag.InitialReport = initialReport.Success ? initialReport.Data : null;
        return View();
    }
}

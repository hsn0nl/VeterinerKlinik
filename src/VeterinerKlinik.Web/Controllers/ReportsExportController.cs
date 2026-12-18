using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Security;
using VeterinerKlinik.Web.Services.Common;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers;

[Authorize]
public class ReportsExportController : MvcControllerBase
{
    private const string ExcelMime = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private const string PdfMime = "application/pdf";
    private const int MaxExportRows = 5000;
    private static readonly CultureInfo TrCulture = new("tr-TR");

    private readonly IDocumentExportService _exportService;
    private readonly IReportService _reportService;
    private readonly IAppointmentService _appointmentService;
    private readonly IPetService _petService;
    private readonly IVaccinationService _vaccinationService;
    private readonly IServiceCatalogService _serviceCatalogService;
    private readonly IVeterinarianService _veterinarianService;
    private readonly IClinicService _clinicService;

    public ReportsExportController(
        IDocumentExportService exportService,
        IReportService reportService,
        IAppointmentService appointmentService,
        IPetService petService,
        IVaccinationService vaccinationService,
        IServiceCatalogService serviceCatalogService,
        IVeterinarianService veterinarianService,
        IClinicService clinicService)
    {
        _exportService = exportService;
        _reportService = reportService;
        _appointmentService = appointmentService;
        _petService = petService;
        _vaccinationService = vaccinationService;
        _serviceCatalogService = serviceCatalogService;
        _veterinarianService = veterinarianService;
        _clinicService = clinicService;
    }

    // 1. Hizmet Türüne Göre Randevu ve Ciro Raporu (Admin)
    [HttpGet]
    [Authorize(Roles = SeedData.RoleAdmin)]
    public async Task<IActionResult> RevenueExcel(DateOnly? startDate, DateOnly? endDate, int? clinicId)
    {
        var spec = await BuildRevenueSpecAsync(startDate, endDate, clinicId);
        if (spec is null) return BadRequest("Geçersiz tarih aralığı.");
        return File(_exportService.BuildExcel(spec), ExcelMime, SafeFileName(spec.FileBaseName, "xlsx"));
    }

    [HttpGet]
    [Authorize(Roles = SeedData.RoleAdmin)]
    public async Task<IActionResult> RevenuePdf(DateOnly? startDate, DateOnly? endDate, int? clinicId)
    {
        var spec = await BuildRevenueSpecAsync(startDate, endDate, clinicId);
        if (spec is null) return BadRequest("Geçersiz tarih aralığı.");
        return File(_exportService.BuildPdf(spec), PdfMime, SafeFileName(spec.FileBaseName, "pdf"));
    }

    // 2. Randevular (Admin / Veteriner / Üye scope korumalı)
    [HttpGet]
    public async Task<IActionResult> AppointmentsExcel(string scope = "member", AppointmentStatus? status = null, string? search = null)
    {
        var (allowed, spec) = await BuildAppointmentsSpecAsync(scope, status, search);
        if (!allowed) return Forbid();
        return File(_exportService.BuildExcel(spec!), ExcelMime, SafeFileName(spec!.FileBaseName, "xlsx"));
    }

    [HttpGet]
    public async Task<IActionResult> AppointmentsPdf(string scope = "member", AppointmentStatus? status = null, string? search = null)
    {
        var (allowed, spec) = await BuildAppointmentsSpecAsync(scope, status, search);
        if (!allowed) return Forbid();
        return File(_exportService.BuildPdf(spec!), PdfMime, SafeFileName(spec!.FileBaseName, "pdf"));
    }

    // 3. Evcil Hayvanlar (Admin tümü, Üye yalnızca kendininkiler)
    [HttpGet]
    public async Task<IActionResult> PetsExcel(string? search = null)
    {
        var spec = await BuildPetsSpecAsync(search);
        return File(_exportService.BuildExcel(spec), ExcelMime, SafeFileName(spec.FileBaseName, "xlsx"));
    }

    [HttpGet]
    public async Task<IActionResult> PetsPdf(string? search = null)
    {
        var spec = await BuildPetsSpecAsync(search);
        return File(_exportService.BuildPdf(spec), PdfMime, SafeFileName(spec.FileBaseName, "pdf"));
    }

    // 4. Aşı Takvimi ve Kayıtları (Admin/Vet tümü, Üye yalnızca kendi hayvanları)
    [HttpGet]
    public async Task<IActionResult> VaccinationsExcel(string? filter = null, string? search = null)
    {
        var spec = await BuildVaccinationsSpecAsync(filter, search);
        return File(_exportService.BuildExcel(spec), ExcelMime, SafeFileName(spec.FileBaseName, "xlsx"));
    }

    [HttpGet]
    public async Task<IActionResult> VaccinationsPdf(string? filter = null, string? search = null)
    {
        var spec = await BuildVaccinationsSpecAsync(filter, search);
        return File(_exportService.BuildPdf(spec), PdfMime, SafeFileName(spec.FileBaseName, "pdf"));
    }

    // 5. Hizmetler (Admin)
    [HttpGet]
    [Authorize(Roles = SeedData.RoleAdmin)]
    public async Task<IActionResult> ServicesExcel(int? clinicId = null)
    {
        var spec = await BuildServicesSpecAsync(clinicId);
        return File(_exportService.BuildExcel(spec), ExcelMime, SafeFileName(spec.FileBaseName, "xlsx"));
    }

    [HttpGet]
    [Authorize(Roles = SeedData.RoleAdmin)]
    public async Task<IActionResult> ServicesPdf(int? clinicId = null)
    {
        var spec = await BuildServicesSpecAsync(clinicId);
        return File(_exportService.BuildPdf(spec), PdfMime, SafeFileName(spec.FileBaseName, "pdf"));
    }

    // 6. Veteriner Hekimler (Admin)
    [HttpGet]
    [Authorize(Roles = SeedData.RoleAdmin)]
    public async Task<IActionResult> VeterinariansExcel()
    {
        var spec = await BuildVeterinariansSpecAsync();
        return File(_exportService.BuildExcel(spec), ExcelMime, SafeFileName(spec.FileBaseName, "xlsx"));
    }

    [HttpGet]
    [Authorize(Roles = SeedData.RoleAdmin)]
    public async Task<IActionResult> VeterinariansPdf()
    {
        var spec = await BuildVeterinariansSpecAsync();
        return File(_exportService.BuildPdf(spec), PdfMime, SafeFileName(spec.FileBaseName, "pdf"));
    }

    // 7. Klinikler (Admin)
    [HttpGet]
    [Authorize(Roles = SeedData.RoleAdmin)]
    public async Task<IActionResult> ClinicsExcel()
    {
        var spec = await BuildClinicsSpecAsync();
        return File(_exportService.BuildExcel(spec), ExcelMime, SafeFileName(spec.FileBaseName, "xlsx"));
    }

    [HttpGet]
    [Authorize(Roles = SeedData.RoleAdmin)]
    public async Task<IActionResult> ClinicsPdf()
    {
        var spec = await BuildClinicsSpecAsync();
        return File(_exportService.BuildPdf(spec), PdfMime, SafeFileName(spec.FileBaseName, "pdf"));
    }

    private async Task<ExportDocumentSpec?> BuildRevenueSpecAsync(DateOnly? startDate, DateOnly? endDate, int? clinicId)
    {
        var result = await _reportService.GetServiceRevenueReportAsync(startDate, endDate, clinicId);
        if (!result.Success || result.Data is null) return null;

        var data = result.Data;
        var activeCount = data.Items.Sum(x => x.ActiveOrCompletedAppointments);
        var completedCount = data.Items.Sum(x => x.CompletedAppointments);
        var avg = activeCount > 0 ? data.GrandTotalRevenue / activeCount : 0m;

        var filters = new List<string>();
        if (startDate.HasValue || endDate.HasValue)
        {
            filters.Add($"Tarih: {(startDate?.ToString("dd.MM.yyyy") ?? "Başlangıç")} – {(endDate?.ToString("dd.MM.yyyy") ?? "Bugün")}");
        }
        else
        {
            filters.Add("Tarih: Tüm Zamanlar");
        }

        if (clinicId.HasValue)
        {
            var clinic = (await _clinicService.GetAllClinicsAsync()).FirstOrDefault(c => c.Id == clinicId.Value);
            filters.Add($"Klinik: {clinic?.Name ?? $"#{clinicId.Value}"}");
        }
        else
        {
            filters.Add("Klinik: Tümü");
        }

        return new ExportDocumentSpec
        {
            ReportTitle = "Hizmet Türüne Göre Randevu ve Ciro Raporu",
            SheetName = "Ciro Raporu",
            FileBaseName = "patiklinik_ciro_raporu",
            FilterSummary = string.Join("  ·  ", filters),
            PreparedBy = GetPreparedBy(),
            Landscape = true,
            Kpis =
            [
                new("Toplam Randevu", data.GrandTotalAppointments.ToString("N0", TrCulture)),
                new("Onaylı / Tamamlanan Gelir", $"{data.GrandTotalRevenue.ToString("N2", TrCulture)} ₺", Highlight: true),
                new("Ortalama Randevu Tutarı", $"{avg.ToString("N2", TrCulture)} ₺"),
                new("Hizmet Kalemi", data.Items.Count.ToString("N0", TrCulture))
            ],
            Columns =
            [
                new("Klinik", ExportColumnFormat.Text, ExportAlignment.Left, 28, 2.2f),
                new("Hizmet", ExportColumnFormat.Text, ExportAlignment.Left, 24, 2.0f),
                new("Toplam Randevu", ExportColumnFormat.Integer, ExportAlignment.Right, 16, 1.1f),
                new("Onaylı / Tamamlanan", ExportColumnFormat.Integer, ExportAlignment.Right, 19, 1.2f),
                new("Tamamlanan", ExportColumnFormat.Integer, ExportAlignment.Right, 14, 1.0f),
                new("Toplam Ciro", ExportColumnFormat.Currency, ExportAlignment.Right, 18, 1.3f)
            ],
            Rows = data.Items.Select(item => new object?[]
            {
                item.ClinicName,
                item.ServiceName,
                item.TotalAppointments,
                item.ActiveOrCompletedAppointments,
                item.CompletedAppointments,
                item.TotalRevenue
            }).ToList(),
            TotalRow =
            [
                "GENEL TOPLAM",
                $"{data.Items.Count} hizmet",
                data.GrandTotalAppointments,
                activeCount,
                completedCount,
                data.GrandTotalRevenue
            ],
            Footnote = "Gelir toplamları yalnızca 'Onaylandı' ve 'Tamamlandı' durumundaki randevuları içerir."
        };
    }

    private async Task<(bool Allowed, ExportDocumentSpec? Spec)> BuildAppointmentsSpecAsync(string scope, AppointmentStatus? status, string? search)
    {
        var normalizedScope = (scope ?? "member").Trim().ToLowerInvariant();
        string? ownerId = null;
        string? vetUserId = null;
        string title;
        string fileBase;

        if (normalizedScope == "admin")
        {
            if (!User.IsAdmin()) return (false, null);
            title = "Tüm Randevular Raporu";
            fileBase = "patiklinik_tum_randevular";
        }
        else if (normalizedScope == "vet")
        {
            if (!User.IsVeteriner()) return (false, null);
            vetUserId = User.GetUserId();
            title = "Veteriner Hekim Randevu Raporu";
            fileBase = "patiklinik_hekim_randevular";
        }
        else
        {
            ownerId = User.GetUserId();
            title = "Randevu Geçmişim";
            fileBase = "patiklinik_randevularim";
        }

        var paged = await _appointmentService.GetPagedAppointmentsAsync(
            page: 1,
            pageSize: MaxExportRows,
            ownerId: ownerId,
            vetUserId: vetUserId,
            status: status,
            search: search,
            maxPageSize: MaxExportRows);

        var items = paged.Items;
        var pendingCount = items.Count(a => a.Status == AppointmentStatus.Pending);
        var activeOrDone = items.Count(a => a.Status is AppointmentStatus.Approved or AppointmentStatus.Completed);
        var activeRevenue = items
            .Where(a => a.Status is AppointmentStatus.Approved or AppointmentStatus.Completed)
            .Sum(a => a.Fee);

        var filters = new List<string>
        {
            status.HasValue ? $"Durum: {TurkishDisplayHelper.GetStatusText(status.Value)}" : "Durum: Tümü"
        };
        if (!string.IsNullOrWhiteSpace(search))
        {
            filters.Add($"Arama: \"{search.Trim()}\"");
        }

        var spec = new ExportDocumentSpec
        {
            ReportTitle = title,
            SheetName = "Randevular",
            FileBaseName = fileBase,
            FilterSummary = string.Join("  ·  ", filters),
            PreparedBy = GetPreparedBy(),
            Landscape = true,
            Kpis =
            [
                new("Toplam Kayıt", items.Count.ToString("N0", TrCulture)),
                new("Bekleyen", pendingCount.ToString("N0", TrCulture)),
                new("Onaylı / Tamamlanan", activeOrDone.ToString("N0", TrCulture)),
                new("Onaylı Tutar", $"{activeRevenue.ToString("N2", TrCulture)} ₺", Highlight: true)
            ],
            Columns =
            [
                new("Tarih / Saat", ExportColumnFormat.DateTime, ExportAlignment.Left, 18, 1.3f),
                new("Evcil Hayvan", ExportColumnFormat.Text, ExportAlignment.Left, 15, 1.0f),
                new("Sahibi", ExportColumnFormat.Text, ExportAlignment.Left, 18, 1.2f),
                new("Klinik", ExportColumnFormat.Text, ExportAlignment.Left, 27, 2.0f),
                new("Veteriner Hekim", ExportColumnFormat.Text, ExportAlignment.Left, 23, 1.55f),
                new("Hizmet", ExportColumnFormat.Text, ExportAlignment.Left, 18, 1.2f),
                new("Süre (dk)", ExportColumnFormat.Integer, ExportAlignment.Right, 10, 0.65f),
                new("Ücret", ExportColumnFormat.Currency, ExportAlignment.Right, 14, 0.95f),
                new("Durum", ExportColumnFormat.StatusBadge, ExportAlignment.Center, 13, 0.9f)
            ],
            Rows = items.Select(a => new object?[]
            {
                a.StartDateTime,
                a.PetName,
                a.OwnerName,
                a.ClinicName,
                a.VeterinarianName,
                a.ServiceName,
                a.DurationMinutes,
                a.Fee,
                a.StatusText
            }).ToList(),
            TotalRow =
            [
                "TOPLAM",
                $"{items.Count} randevu",
                null, null, null, null,
                items.Sum(a => a.DurationMinutes),
                activeRevenue,
                null
            ],
            Footnote = paged.TotalCount > items.Count
                ? $"Performans güvenliği gereği ilk {MaxExportRows} kayıt dışa aktarıldı (Toplam eşleşen: {paged.TotalCount}). Ücret toplamı onaylı/tamamlanan randevulara aittir."
                : "Ücret toplamı yalnızca 'Onaylandı' ve 'Tamamlandı' durumundaki randevuları kapsar."
        };

        return (true, spec);
    }

    private async Task<ExportDocumentSpec> BuildPetsSpecAsync(string? search)
    {
        var isAdmin = User.IsAdmin();
        var paged = await _petService.GetPagedPetsAsync(
            page: 1,
            pageSize: MaxExportRows,
            ownerId: isAdmin ? null : User.GetUserId(),
            search: search,
            maxPageSize: MaxExportRows);

        var items = paged.Items;
        var speciesCount = items.Select(p => p.Species).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        var avgWeight = items.Count > 0 ? items.Average(p => p.WeightKg) : 0m;

        var columns = new List<ExportColumnSpec>
        {
            new("Ad", ExportColumnFormat.Text, ExportAlignment.Left, 18, 1.2f)
        };
        if (isAdmin)
        {
            columns.Add(new("Sahibi", ExportColumnFormat.Text, ExportAlignment.Left, 22, 1.5f));
        }
        columns.AddRange(
        [
            new("Tür", ExportColumnFormat.Text, ExportAlignment.Left, 14, 1.0f),
            new("Irk", ExportColumnFormat.Text, ExportAlignment.Left, 22, 1.5f),
            new("Doğum Tarihi", ExportColumnFormat.Date, ExportAlignment.Center, 15, 1.0f),
            new("Kilo (kg)", ExportColumnFormat.Decimal, ExportAlignment.Right, 12, 0.8f)
        ]);

        return new ExportDocumentSpec
        {
            ReportTitle = isAdmin ? "Tüm Evcil Hayvanlar Listesi" : "Evcil Hayvanlarım Listesi",
            SheetName = "Evcil Hayvanlar",
            FileBaseName = isAdmin ? "patiklinik_evcil_hayvanlar" : "patiklinik_hayvanlarim",
            FilterSummary = string.IsNullOrWhiteSpace(search) ? "Arama: Tümü" : $"Arama: \"{search.Trim()}\"",
            PreparedBy = GetPreparedBy(),
            Landscape = false,
            Kpis =
            [
                new("Toplam Hayvan", items.Count.ToString("N0", TrCulture)),
                new("Farklı Tür", speciesCount.ToString("N0", TrCulture)),
                new("Ortalama Kilo", $"{avgWeight.ToString("0.##", TrCulture)} kg")
            ],
            Columns = columns,
            Rows = items.Select(p => isAdmin
                ? new object?[] { p.Name, p.OwnerName, p.Species, p.Breed, p.BirthDate, p.WeightKg }
                : new object?[] { p.Name, p.Species, p.Breed, p.BirthDate, p.WeightKg }).ToList(),
            Footnote = paged.TotalCount > items.Count
                ? $"Performans güvenliği gereği ilk {MaxExportRows} kayıt dışa aktarıldı (Toplam eşleşen: {paged.TotalCount})."
                : null
        };
    }

    private async Task<ExportDocumentSpec> BuildVaccinationsSpecAsync(string? filter, string? search)
    {
        var paged = await _vaccinationService.GetPagedVaccinationsAsync(
            User.GetUserId(),
            User.IsAdmin(),
            User.IsVeteriner(),
            page: 1,
            pageSize: MaxExportRows,
            filter: filter,
            search: search,
            maxPageSize: MaxExportRows);

        var items = paged.Items;
        var overdueCount = items.Count(v => v.IsOverdue);
        var singleCount = items.Count(v => !v.NextDueDate.HasValue);
        var plannedCount = items.Count - overdueCount - singleCount;

        var filterLabel = filter?.Trim().ToLowerInvariant() switch
        {
            "upcoming" => "Planlı (Yaklaşan)",
            "overdue" => "Gecikmiş",
            "single" => "Tek Doz",
            _ => "Tümü"
        };

        var filters = new List<string> { $"Durum: {filterLabel}" };
        if (!string.IsNullOrWhiteSpace(search))
        {
            filters.Add($"Arama: \"{search.Trim()}\"");
        }

        return new ExportDocumentSpec
        {
            ReportTitle = "Aşı Takvimi ve Kayıtları",
            SheetName = "Aşı Kayıtları",
            FileBaseName = "patiklinik_asi_takvimi",
            FilterSummary = string.Join("  ·  ", filters),
            PreparedBy = GetPreparedBy(),
            Landscape = true,
            Kpis =
            [
                new("Toplam Kayıt", items.Count.ToString("N0", TrCulture)),
                new("Planlı", plannedCount.ToString("N0", TrCulture)),
                new("Gecikmiş", overdueCount.ToString("N0", TrCulture), Highlight: overdueCount > 0),
                new("Tek Doz", singleCount.ToString("N0", TrCulture))
            ],
            Columns =
            [
                new("Evcil Hayvan", ExportColumnFormat.Text, ExportAlignment.Left, 16, 1.1f),
                new("Aşı Adı", ExportColumnFormat.Text, ExportAlignment.Left, 24, 1.7f),
                new("Yapıldığı Tarih", ExportColumnFormat.Date, ExportAlignment.Center, 15, 1.0f),
                new("Sonraki Doz", ExportColumnFormat.Date, ExportAlignment.Center, 15, 1.0f),
                new("Durum", ExportColumnFormat.StatusBadge, ExportAlignment.Center, 13, 0.9f),
                new("Hekim", ExportColumnFormat.Text, ExportAlignment.Left, 22, 1.5f),
                new("Notlar", ExportColumnFormat.Text, ExportAlignment.Left, 30, 2.0f)
            ],
            Rows = items.Select(v => new object?[]
            {
                v.PetName,
                v.VaccineName,
                v.DateAdministered,
                v.NextDueDate,
                !v.NextDueDate.HasValue ? "Tek Doz" : (v.IsOverdue ? "Gecikmiş" : "Planlı"),
                v.VeterinarianName ?? "-",
                v.Notes ?? "-"
            }).ToList(),
            Footnote = paged.TotalCount > items.Count
                ? $"Performans güvenliği gereği ilk {MaxExportRows} kayıt dışa aktarıldı (Toplam eşleşen: {paged.TotalCount})."
                : null
        };
    }

    private async Task<ExportDocumentSpec> BuildServicesSpecAsync(int? clinicId)
    {
        var items = await _serviceCatalogService.GetServicesAsync(clinicId, onlyActive: false);
        var clinicFilterText = "Tümü";
        if (clinicId.HasValue)
        {
            var clinic = (await _clinicService.GetAllClinicsAsync()).FirstOrDefault(c => c.Id == clinicId.Value);
            clinicFilterText = clinic?.Name ?? $"#{clinicId.Value}";
        }

        return new ExportDocumentSpec
        {
            ReportTitle = "Klinik Hizmetleri Tarifesi",
            SheetName = "Hizmetler",
            FileBaseName = "patiklinik_hizmetler",
            FilterSummary = $"Klinik: {clinicFilterText}",
            PreparedBy = GetPreparedBy(),
            Landscape = true,
            Kpis =
            [
                new("Toplam Hizmet", items.Count.ToString("N0", TrCulture)),
                new("Aktif Hizmet", items.Count(s => s.IsActive).ToString("N0", TrCulture)),
                new("Ortalama Ücret", items.Count > 0 ? $"{items.Average(s => s.Price).ToString("N2", TrCulture)} ₺" : "0,00 ₺")
            ],
            Columns =
            [
                new("Klinik", ExportColumnFormat.Text, ExportAlignment.Left, 28, 2.0f),
                new("Hizmet Adı", ExportColumnFormat.Text, ExportAlignment.Left, 22, 1.6f),
                new("Açıklama", ExportColumnFormat.Text, ExportAlignment.Left, 36, 2.6f),
                new("Süre (dk)", ExportColumnFormat.Integer, ExportAlignment.Right, 12, 0.8f),
                new("Ücret", ExportColumnFormat.Currency, ExportAlignment.Right, 16, 1.1f),
                new("Durum", ExportColumnFormat.StatusBadge, ExportAlignment.Center, 12, 0.8f)
            ],
            Rows = items.Select(s => new object?[]
            {
                s.ClinicName,
                s.Name,
                s.Description ?? "-",
                s.DurationMinutes,
                s.Price,
                s.IsActive ? "Aktif" : "Pasif"
            }).ToList()
        };
    }

    private async Task<ExportDocumentSpec> BuildVeterinariansSpecAsync()
    {
        var items = await _veterinarianService.GetVeterinariansAsync(onlyActive: false);
        return new ExportDocumentSpec
        {
            ReportTitle = "Veteriner Hekimler Listesi",
            SheetName = "Veteriner Hekimler",
            FileBaseName = "patiklinik_hekimler",
            PreparedBy = GetPreparedBy(),
            Landscape = true,
            Kpis =
            [
                new("Toplam Hekim", items.Count.ToString("N0", TrCulture)),
                new("Aktif Hekim", items.Count(v => v.IsActive).ToString("N0", TrCulture)),
                new("Klinik Sayısı", items.Select(v => v.ClinicId).Distinct().Count().ToString("N0", TrCulture))
            ],
            Columns =
            [
                new("Hekim", ExportColumnFormat.Text, ExportAlignment.Left, 24, 1.6f),
                new("Klinik", ExportColumnFormat.Text, ExportAlignment.Left, 26, 1.8f),
                new("Uzmanlık Alanları", ExportColumnFormat.Text, ExportAlignment.Left, 28, 1.9f),
                new("Verdiği Hizmetler", ExportColumnFormat.Text, ExportAlignment.Left, 34, 2.3f),
                new("Durum", ExportColumnFormat.StatusBadge, ExportAlignment.Center, 12, 0.8f)
            ],
            Rows = items.Select(v => new object?[]
            {
                v.DisplayName,
                v.ClinicName,
                v.Specializations.Count > 0 ? string.Join(", ", v.Specializations) : "-",
                v.Services.Count > 0 ? string.Join(", ", v.Services.Select(s => s.Name)) : "-",
                v.IsActive ? "Aktif" : "Pasif"
            }).ToList()
        };
    }

    private async Task<ExportDocumentSpec> BuildClinicsSpecAsync()
    {
        var items = await _clinicService.GetAllClinicsAsync(onlyActive: false);
        return new ExportDocumentSpec
        {
            ReportTitle = "Klinikler Listesi",
            SheetName = "Klinikler",
            FileBaseName = "patiklinik_klinikler",
            PreparedBy = GetPreparedBy(),
            Landscape = true,
            Kpis =
            [
                new("Toplam Klinik", items.Count.ToString("N0", TrCulture)),
                new("Aktif Klinik", items.Count(c => c.IsActive).ToString("N0", TrCulture)),
                new("Toplam Hizmet", items.Sum(c => c.Services.Count).ToString("N0", TrCulture))
            ],
            Columns =
            [
                new("Klinik Adı", ExportColumnFormat.Text, ExportAlignment.Left, 28, 1.9f),
                new("Adres", ExportColumnFormat.Text, ExportAlignment.Left, 38, 2.6f),
                new("Telefon", ExportColumnFormat.Text, ExportAlignment.Left, 18, 1.2f),
                new("Hizmet Sayısı", ExportColumnFormat.Integer, ExportAlignment.Right, 14, 0.9f),
                new("Durum", ExportColumnFormat.StatusBadge, ExportAlignment.Center, 12, 0.8f)
            ],
            Rows = items.Select(c => new object?[]
            {
                c.Name,
                c.Address,
                c.Phone,
                c.Services.Count,
                c.IsActive ? "Aktif" : "Pasif"
            }).ToList()
        };
    }

    private string GetPreparedBy()
    {
        var fullName = User.FindFirst("FullName")?.Value;
        return !string.IsNullOrWhiteSpace(fullName)
            ? fullName
            : (User.Identity?.Name ?? "PatiKlinik Kullanıcısı");
    }

    private static string SafeFileName(string baseName, string ext)
        => $"{baseName}_{DateTime.Now:yyyyMMdd_HHmm}.{ext}";
}

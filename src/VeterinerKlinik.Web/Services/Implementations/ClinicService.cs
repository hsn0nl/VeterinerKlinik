using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Dtos;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Services.Common;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Services.Implementations;

public class ClinicService : IClinicService
{
    private readonly ApplicationDbContext _context;
    private readonly IMemoryCache _cache;

    public ClinicService(ApplicationDbContext context, IMemoryCache cache)
    {
        _context = context;
        _cache = cache;
    }

    public async Task<List<ClinicDto>> GetAllClinicsAsync(bool onlyActive = false)
    {
        var cacheKey = onlyActive ? CacheKeys.ActiveClinics : CacheKeys.AllClinics;
        if (_cache.TryGetValue(cacheKey, out List<ClinicDto>? cached) && cached is not null)
        {
            return cached;
        }

        var query = _context.Clinics
            .AsNoTracking()
            .AsSplitQuery()
            .Include(c => c.WorkingHours)
            .Include(c => c.Services)
            .AsQueryable();

        if (onlyActive)
        {
            query = query.Where(c => c.IsActive);
        }

        var clinics = await query.OrderBy(c => c.Name).ToListAsync();
        var result = clinics.Select(c => MapToDto(c, onlyActive)).ToList();

        _cache.Set(cacheKey, result, new MemoryCacheEntryOptions
        {
            SlidingExpiration = TimeSpan.FromMinutes(5)
        });

        return result;
    }

    public async Task<ClinicDto?> GetClinicByIdAsync(int id)
    {
        var clinic = await _context.Clinics
            .AsNoTracking()
            .Include(c => c.WorkingHours)
            .Include(c => c.Services)
            .FirstOrDefaultAsync(c => c.Id == id);

        return clinic is null ? null : MapToDto(clinic, onlyActiveServices: false);
    }

    public async Task<ServiceResult<Clinic>> CreateClinicAsync(Clinic clinic)
    {
        clinic.Name = clinic.Name.Trim();
        clinic.Address = clinic.Address.Trim();
        clinic.Phone = clinic.Phone.Trim();

        // Yeni klinik için varsayılan çalışma saatleri ekle
        if (clinic.WorkingHours.Count == 0)
        {
            foreach (DayOfWeek day in Enum.GetValues<DayOfWeek>())
            {
                clinic.WorkingHours.Add(new ClinicWorkingHour
                {
                    DayOfWeek = day,
                    OpenTime = day == DayOfWeek.Sunday ? new TimeOnly(0, 0) : new TimeOnly(9, 0),
                    CloseTime = day == DayOfWeek.Sunday ? new TimeOnly(0, 0) : new TimeOnly(18, 0),
                    IsClosed = day == DayOfWeek.Sunday
                });
            }
        }

        _context.Clinics.Add(clinic);
        await _context.SaveChangesAsync();
        CacheKeys.InvalidateClinicCatalog(_cache);
        return ServiceResult<Clinic>.Ok(clinic);
    }

    public async Task<ServiceResult<Clinic>> UpdateClinicAsync(Clinic clinic)
    {
        var existing = await _context.Clinics.FindAsync(clinic.Id);
        if (existing is null)
        {
            return ServiceResult<Clinic>.Fail(ServiceErrorCode.NotFound, "Klinik bulunamadı.");
        }

        existing.Name = clinic.Name.Trim();
        existing.Address = clinic.Address.Trim();
        existing.Phone = clinic.Phone.Trim();
        existing.Description = clinic.Description?.Trim();
        existing.IsActive = clinic.IsActive;

        await _context.SaveChangesAsync();
        CacheKeys.InvalidateClinicCatalog(_cache);
        return ServiceResult<Clinic>.Ok(existing);
    }

    public async Task<ServiceResult> DeleteClinicAsync(int id)
    {
        var clinic = await _context.Clinics
            .Include(c => c.Veterinarians)
            .Include(c => c.Services)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (clinic is null)
        {
            return ServiceResult.Fail(ServiceErrorCode.NotFound, "Klinik bulunamadı.");
        }

        if (clinic.Veterinarians.Count > 0)
        {
            return ServiceResult.Fail(ServiceErrorCode.Conflict, "Bu klinikte kayıtlı veteriner hekimler bulunduğu için silinemez. Önce hekimleri taşıyın veya kliniği pasife alın.");
        }

        var hasAppointments = await _context.Appointments.AnyAsync(a => a.Service != null && a.Service.ClinicId == id);
        if (hasAppointments)
        {
            return ServiceResult.Fail(ServiceErrorCode.Conflict, "Bu kliniğe ait randevu kayıtları bulunduğu için silinemez.");
        }

        _context.Clinics.Remove(clinic);
        await _context.SaveChangesAsync();
        CacheKeys.InvalidateClinicCatalog(_cache);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> UpdateWorkingHoursAsync(int clinicId, List<ClinicWorkingHour> workingHours)
    {
        var clinic = await _context.Clinics
            .Include(c => c.WorkingHours)
            .FirstOrDefaultAsync(c => c.Id == clinicId);

        if (clinic is null)
        {
            return ServiceResult.Fail(ServiceErrorCode.NotFound, "Klinik bulunamadı.");
        }

        foreach (var item in workingHours)
        {
            if (!item.IsClosed && item.CloseTime <= item.OpenTime)
            {
                return ServiceResult.Fail(ServiceErrorCode.ValidationError, $"{TurkishDisplayHelper.GetDayName(item.DayOfWeek)} günü için kapanış saati açılış saatinden sonra olmalıdır.");
            }
        }

        foreach (var item in workingHours)
        {
            var existing = clinic.WorkingHours.FirstOrDefault(w => w.DayOfWeek == item.DayOfWeek);
            if (existing is null)
            {
                clinic.WorkingHours.Add(new ClinicWorkingHour
                {
                    ClinicId = clinicId,
                    DayOfWeek = item.DayOfWeek,
                    OpenTime = item.IsClosed ? new TimeOnly(0, 0) : item.OpenTime,
                    CloseTime = item.IsClosed ? new TimeOnly(0, 0) : item.CloseTime,
                    IsClosed = item.IsClosed
                });
            }
            else
            {
                existing.IsClosed = item.IsClosed;
                existing.OpenTime = item.IsClosed ? new TimeOnly(0, 0) : item.OpenTime;
                existing.CloseTime = item.IsClosed ? new TimeOnly(0, 0) : item.CloseTime;
            }
        }

        await _context.SaveChangesAsync();
        CacheKeys.InvalidateClinicCatalog(_cache);
        return ServiceResult.Ok();
    }

    private static ClinicDto MapToDto(Clinic c, bool onlyActiveServices)
    {
        var orderedDays = new[]
        {
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
            DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
        };

        return new ClinicDto
        {
            Id = c.Id,
            Name = c.Name,
            Address = c.Address,
            Phone = c.Phone,
            Description = c.Description,
            IsActive = c.IsActive,
            WorkingHours = c.WorkingHours
                .OrderBy(w => Array.IndexOf(orderedDays, w.DayOfWeek))
                .Select(w => new ClinicWorkingHourDto
                {
                    Id = w.Id,
                    DayOfWeek = w.DayOfWeek,
                    DayName = TurkishDisplayHelper.GetDayName(w.DayOfWeek),
                    OpenTime = w.OpenTime.ToString("HH:mm"),
                    CloseTime = w.CloseTime.ToString("HH:mm"),
                    IsClosed = w.IsClosed
                }).ToList(),
            Services = c.Services
                .Where(s => !onlyActiveServices || s.IsActive)
                .OrderBy(s => s.Name)
                .Select(s => new ServiceDto
                {
                    Id = s.Id,
                    ClinicId = c.Id,
                    ClinicName = c.Name,
                    Name = s.Name,
                    Description = s.Description,
                    DurationMinutes = s.DurationMinutes,
                    Price = s.Price,
                    IsActive = s.IsActive
                }).ToList()
        };
    }
}

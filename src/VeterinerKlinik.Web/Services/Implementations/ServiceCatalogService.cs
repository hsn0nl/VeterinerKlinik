using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Dtos;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Services.Common;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Services.Implementations;

public class ServiceCatalogService : IServiceCatalogService
{
    private readonly ApplicationDbContext _context;
    private readonly IMemoryCache _cache;

    public ServiceCatalogService(ApplicationDbContext context, IMemoryCache cache)
    {
        _context = context;
        _cache = cache;
    }

    public async Task<List<ServiceDto>> GetServicesAsync(int? clinicId = null, bool onlyActive = false, int? take = null)
    {
        if (!clinicId.HasValue && !take.HasValue)
        {
            var cacheKey = onlyActive ? CacheKeys.ActiveServices : CacheKeys.AllServices;
            if (_cache.TryGetValue(cacheKey, out List<ServiceDto>? cached) && cached is not null)
            {
                return cached;
            }

            var cachedResult = await QueryServicesAsync(clinicId: null, onlyActive, take: null);
            _cache.Set(cacheKey, cachedResult, new MemoryCacheEntryOptions
            {
                SlidingExpiration = TimeSpan.FromMinutes(5)
            });
            return cachedResult;
        }

        return await QueryServicesAsync(clinicId, onlyActive, take);
    }

    private async Task<List<ServiceDto>> QueryServicesAsync(int? clinicId, bool onlyActive, int? take)
    {
        var query = _context.Services
            .AsNoTracking()
            .AsQueryable();

        if (clinicId.HasValue)
        {
            query = query.Where(s => s.ClinicId == clinicId.Value);
        }

        if (onlyActive)
        {
            query = query.Where(s => s.IsActive && s.Clinic != null && s.Clinic.IsActive);
        }

        IQueryable<Service> ordered = query
            .OrderBy(s => s.Clinic!.Name)
            .ThenBy(s => s.Name);

        if (take.HasValue && take.Value > 0)
        {
            ordered = ordered.Take(take.Value);
        }

        return await ordered
            .Select(s => new ServiceDto
            {
                Id = s.Id,
                ClinicId = s.ClinicId,
                ClinicName = s.Clinic != null ? s.Clinic.Name : string.Empty,
                Name = s.Name,
                Description = s.Description,
                DurationMinutes = s.DurationMinutes,
                Price = s.Price,
                IsActive = s.IsActive
            })
            .ToListAsync();
    }

    public async Task<ServiceDto?> GetServiceByIdAsync(int id)
    {
        return await _context.Services
            .AsNoTracking()
            .Include(s => s.Clinic)
            .Where(s => s.Id == id)
            .Select(s => new ServiceDto
            {
                Id = s.Id,
                ClinicId = s.ClinicId,
                ClinicName = s.Clinic != null ? s.Clinic.Name : string.Empty,
                Name = s.Name,
                Description = s.Description,
                DurationMinutes = s.DurationMinutes,
                Price = s.Price,
                IsActive = s.IsActive
            })
            .FirstOrDefaultAsync();
    }

    public async Task<ServiceResult<Service>> CreateServiceAsync(Service service)
    {
        var clinicExists = await _context.Clinics.AnyAsync(c => c.Id == service.ClinicId);
        if (!clinicExists)
        {
            return ServiceResult<Service>.Fail(ServiceErrorCode.ValidationError, "Seçilen klinik bulunamadı.");
        }

        service.Name = service.Name.Trim();
        service.Description = service.Description?.Trim();

        _context.Services.Add(service);
        await _context.SaveChangesAsync();
        CacheKeys.InvalidateServices(_cache);
        return ServiceResult<Service>.Ok(service);
    }

    public async Task<ServiceResult<Service>> UpdateServiceAsync(Service service)
    {
        var existing = await _context.Services.FindAsync(service.Id);
        if (existing is null)
        {
            return ServiceResult<Service>.Fail(ServiceErrorCode.NotFound, "Hizmet bulunamadı.");
        }

        var clinicExists = await _context.Clinics.AnyAsync(c => c.Id == service.ClinicId);
        if (!clinicExists)
        {
            return ServiceResult<Service>.Fail(ServiceErrorCode.ValidationError, "Seçilen klinik bulunamadı.");
        }

        existing.ClinicId = service.ClinicId;
        existing.Name = service.Name.Trim();
        existing.Description = service.Description?.Trim();
        existing.DurationMinutes = service.DurationMinutes;
        existing.Price = service.Price;
        existing.IsActive = service.IsActive;

        await _context.SaveChangesAsync();
        CacheKeys.InvalidateServices(_cache);
        return ServiceResult<Service>.Ok(existing);
    }

    public async Task<ServiceResult> DeleteServiceAsync(int id)
    {
        var service = await _context.Services.FindAsync(id);
        if (service is null)
        {
            return ServiceResult.Fail(ServiceErrorCode.NotFound, "Hizmet bulunamadı.");
        }

        var hasAppointments = await _context.Appointments.AnyAsync(a => a.ServiceId == id);
        if (hasAppointments)
        {
            return ServiceResult.Fail(ServiceErrorCode.Conflict, "Bu hizmete ait randevu kayıtları olduğu için silinemez. Bunun yerine hizmeti pasife alabilirsiniz.");
        }

        _context.Services.Remove(service);
        await _context.SaveChangesAsync();
        CacheKeys.InvalidateServices(_cache);
        return ServiceResult.Ok();
    }
}

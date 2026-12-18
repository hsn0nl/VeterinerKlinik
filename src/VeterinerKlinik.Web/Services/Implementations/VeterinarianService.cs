using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Dtos;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Services.Common;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Services.Implementations;

public class VeterinarianService : IVeterinarianService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IMemoryCache _cache;

    public VeterinarianService(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IMemoryCache cache)
    {
        _context = context;
        _userManager = userManager;
        _cache = cache;
    }

    public async Task<List<VeterinarianDto>> GetVeterinariansAsync(
        int? clinicId = null,
        int? specializationId = null,
        int? serviceId = null,
        bool onlyActive = true,
        int? take = null)
    {
        if (!clinicId.HasValue && !specializationId.HasValue && !serviceId.HasValue)
        {
            var cacheKey = onlyActive ? CacheKeys.ActiveVeterinarians : CacheKeys.AllVeterinarians;
            if (!_cache.TryGetValue(cacheKey, out List<VeterinarianDto>? cached) || cached is null)
            {
                cached = await QueryVeterinariansAsync(null, null, null, onlyActive, null);
                _cache.Set(cacheKey, cached, new MemoryCacheEntryOptions
                {
                    SlidingExpiration = TimeSpan.FromMinutes(5)
                });
            }

            return take.HasValue && take.Value > 0 ? cached.Take(take.Value).ToList() : cached;
        }

        return await QueryVeterinariansAsync(clinicId, specializationId, serviceId, onlyActive, take);
    }

    private async Task<List<VeterinarianDto>> QueryVeterinariansAsync(
        int? clinicId,
        int? specializationId,
        int? serviceId,
        bool onlyActive,
        int? take)
    {
        var query = _context.Veterinarians
            .AsNoTracking()
            .AsSplitQuery()
            .Include(v => v.User)
            .Include(v => v.Clinic)
            .Include(v => v.Specializations).ThenInclude(vs => vs.Specialization)
            .Include(v => v.Services).ThenInclude(vs => vs.Service)
            .Include(v => v.Availabilities)
            .AsQueryable();

        if (onlyActive)
        {
            query = query.Where(v => v.IsActive && v.Clinic != null && v.Clinic.IsActive);
        }

        if (clinicId.HasValue)
        {
            query = query.Where(v => v.ClinicId == clinicId.Value);
        }

        if (specializationId.HasValue)
        {
            query = query.Where(v => v.Specializations.Any(s => s.SpecializationId == specializationId.Value));
        }

        if (serviceId.HasValue)
        {
            query = query.Where(v => v.Services.Any(s => s.ServiceId == serviceId.Value));
        }

        IQueryable<Veterinarian> ordered = query
            .OrderBy(v => v.Clinic!.Name)
            .ThenBy(v => v.User!.FullName);

        if (take.HasValue && take.Value > 0)
        {
            ordered = ordered.Take(take.Value);
        }

        var vets = await ordered.ToListAsync();

        return vets.Select(MapToDto).ToList();
    }

    public async Task<VeterinarianDto?> GetVeterinarianByIdAsync(int id)
    {
        var vet = await _context.Veterinarians
            .AsNoTracking()
            .AsSplitQuery()
            .Include(v => v.User)
            .Include(v => v.Clinic)
            .Include(v => v.Specializations).ThenInclude(vs => vs.Specialization)
            .Include(v => v.Services).ThenInclude(vs => vs.Service)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == id);

        return vet is null ? null : MapToDto(vet);
    }

    public async Task<VeterinarianDto?> GetVeterinarianByUserIdAsync(string userId)
    {
        var vet = await _context.Veterinarians
            .AsNoTracking()
            .AsSplitQuery()
            .Include(v => v.User)
            .Include(v => v.Clinic)
            .Include(v => v.Specializations).ThenInclude(vs => vs.Specialization)
            .Include(v => v.Services).ThenInclude(vs => vs.Service)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.UserId == userId);

        return vet is null ? null : MapToDto(vet);
    }

    public async Task<ServiceResult<int>> CreateVeterinarianAsync(
        string fullName,
        string email,
        string password,
        int clinicId,
        string title,
        string? bio,
        List<int> specializationIds,
        List<int> serviceIds)
    {
        var clinic = await _context.Clinics.FindAsync(clinicId);
        if (clinic is null)
        {
            return ServiceResult<int>.Fail(ServiceErrorCode.ValidationError, "Seçilen klinik bulunamadı.");
        }

        var existingUser = await _userManager.FindByEmailAsync(email.Trim());
        if (existingUser is not null)
        {
            return ServiceResult<int>.Fail(ServiceErrorCode.Conflict, "Bu e-posta adresi ile kayıtlı bir kullanıcı zaten mevcut.");
        }

        var user = new ApplicationUser
        {
            UserName = email.Trim(),
            Email = email.Trim(),
            FullName = fullName.Trim(),
            EmailConfirmed = true
        };

        var createResult = await _userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            var err = string.Join(" ", createResult.Errors.Select(e => e.Description));
            return ServiceResult<int>.Fail(ServiceErrorCode.ValidationError, err);
        }

        await _userManager.AddToRoleAsync(user, SeedData.RoleVeteriner);

        var validServiceIds = await _context.Services
            .Where(s => s.ClinicId == clinicId && serviceIds.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync();

        var validSpecIds = await _context.Specializations
            .Where(s => specializationIds.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync();

        var vet = new Veterinarian
        {
            UserId = user.Id,
            ClinicId = clinicId,
            Title = string.IsNullOrWhiteSpace(title) ? "Vet. Hek." : title.Trim(),
            Bio = bio?.Trim(),
            IsActive = true,
            Specializations = validSpecIds.Select(id => new VeterinarianSpecialization { SpecializationId = id }).ToList(),
            Services = validServiceIds.Select(id => new Models.Entities.VeterinarianService { ServiceId = id }).ToList()
        };

        // Varsayılan hafta içi müsaitlik saatleri
        foreach (var day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
        {
            vet.Availabilities.Add(new VeterinarianAvailability
            {
                DayOfWeek = day,
                StartTime = new TimeOnly(9, 0),
                EndTime = new TimeOnly(17, 0),
                IsAvailable = true
            });
        }

        _context.Veterinarians.Add(vet);
        await _context.SaveChangesAsync();
        CacheKeys.InvalidateVeterinarians(_cache);

        return ServiceResult<int>.Ok(vet.Id);
    }

    public async Task<ServiceResult> UpdateVeterinarianAsync(
        int id,
        string fullName,
        int clinicId,
        string title,
        string? bio,
        bool isActive,
        List<int> specializationIds,
        List<int> serviceIds)
    {
        var vet = await _context.Veterinarians
            .Include(v => v.User)
            .Include(v => v.Specializations)
            .Include(v => v.Services)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet is null)
        {
            return ServiceResult.Fail(ServiceErrorCode.NotFound, "Veteriner hekim bulunamadı.");
        }

        if (!await _context.Clinics.AnyAsync(c => c.Id == clinicId))
        {
            return ServiceResult.Fail(ServiceErrorCode.ValidationError, "Seçilen klinik bulunamadı.");
        }

        if (vet.User is not null)
        {
            vet.User.FullName = fullName.Trim();
        }

        vet.ClinicId = clinicId;
        vet.Title = string.IsNullOrWhiteSpace(title) ? "Vet. Hek." : title.Trim();
        vet.Bio = bio?.Trim();
        vet.IsActive = isActive;

        vet.Specializations.Clear();
        var validSpecIds = await _context.Specializations
            .Where(s => specializationIds.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync();
        foreach (var specId in validSpecIds)
        {
            vet.Specializations.Add(new VeterinarianSpecialization { VeterinarianId = vet.Id, SpecializationId = specId });
        }

        vet.Services.Clear();
        var validServiceIds = await _context.Services
            .Where(s => s.ClinicId == clinicId && serviceIds.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync();
        foreach (var srvId in validServiceIds)
        {
            vet.Services.Add(new Models.Entities.VeterinarianService { VeterinarianId = vet.Id, ServiceId = srvId });
        }

        await _context.SaveChangesAsync();
        CacheKeys.InvalidateVeterinarians(_cache);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteVeterinarianAsync(int id)
    {
        var vet = await _context.Veterinarians
            .Include(v => v.User)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet is null)
        {
            return ServiceResult.Fail(ServiceErrorCode.NotFound, "Veteriner hekim bulunamadı.");
        }

        var hasAppointments = await _context.Appointments.AnyAsync(a => a.VeterinarianId == id);
        if (hasAppointments)
        {
            return ServiceResult.Fail(ServiceErrorCode.Conflict, "Bu hekimin randevu kayıtları bulunduğu için silinemez. Bunun yerine hekimi pasife alabilirsiniz.");
        }

        var user = vet.User;
        _context.Veterinarians.Remove(vet);
        await _context.SaveChangesAsync();

        if (user is not null)
        {
            await _userManager.DeleteAsync(user);
        }

        CacheKeys.InvalidateVeterinarians(_cache);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult<List<VeterinarianAvailabilityDto>>> GetAvailabilitiesAsync(int veterinarianId)
    {
        if (!await _context.Veterinarians.AnyAsync(v => v.Id == veterinarianId))
        {
            return ServiceResult<List<VeterinarianAvailabilityDto>>.Fail(ServiceErrorCode.NotFound, "Veteriner hekim bulunamadı.");
        }

        var orderedDays = new[]
        {
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
            DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
        };

        var items = await _context.VeterinarianAvailabilities
            .AsNoTracking()
            .Where(a => a.VeterinarianId == veterinarianId)
            .ToListAsync();

        var result = items
            .OrderBy(a => Array.IndexOf(orderedDays, a.DayOfWeek))
            .ThenBy(a => a.StartTime)
            .Select(a => new VeterinarianAvailabilityDto
            {
                Id = a.Id,
                DayOfWeek = a.DayOfWeek,
                DayName = TurkishDisplayHelper.GetDayName(a.DayOfWeek),
                StartTime = a.StartTime.ToString("HH:mm"),
                EndTime = a.EndTime.ToString("HH:mm"),
                IsAvailable = a.IsAvailable
            })
            .ToList();

        return ServiceResult<List<VeterinarianAvailabilityDto>>.Ok(result);
    }

    public async Task<ServiceResult> AddAvailabilityAsync(
        int veterinarianId,
        DayOfWeek dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        string currentUserId,
        bool isAdmin)
    {
        var vet = await _context.Veterinarians.FindAsync(veterinarianId);
        if (vet is null)
        {
            return ServiceResult.Fail(ServiceErrorCode.NotFound, "Veteriner hekim bulunamadı.");
        }

        if (!isAdmin && vet.UserId != currentUserId)
        {
            return ServiceResult.Fail(ServiceErrorCode.Forbidden, "Yalnızca kendi müsaitlik saatlerinizi yönetebilirsiniz.");
        }

        if (endTime <= startTime)
        {
            return ServiceResult.Fail(ServiceErrorCode.ValidationError, "Bitiş saati başlangıç saatinden sonra olmalıdır.");
        }

        _context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
        {
            VeterinarianId = veterinarianId,
            DayOfWeek = dayOfWeek,
            StartTime = startTime,
            EndTime = endTime,
            IsAvailable = true
        });

        await _context.SaveChangesAsync();
        CacheKeys.InvalidateVeterinarians(_cache);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> UpdateAvailabilityAsync(
        int availabilityId,
        DayOfWeek dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        bool isAvailable,
        string currentUserId,
        bool isAdmin)
    {
        var availability = await _context.VeterinarianAvailabilities
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == availabilityId);

        if (availability is null)
        {
            return ServiceResult.Fail(ServiceErrorCode.NotFound, "Müsaitlik kaydı bulunamadı.");
        }

        if (!isAdmin && availability.Veterinarian?.UserId != currentUserId)
        {
            return ServiceResult.Fail(ServiceErrorCode.Forbidden, "Bu müsaitlik kaydını düzenleme yetkiniz yok.");
        }

        if (endTime <= startTime)
        {
            return ServiceResult.Fail(ServiceErrorCode.ValidationError, "Bitiş saati başlangıç saatinden sonra olmalıdır.");
        }

        availability.DayOfWeek = dayOfWeek;
        availability.StartTime = startTime;
        availability.EndTime = endTime;
        availability.IsAvailable = isAvailable;

        await _context.SaveChangesAsync();
        CacheKeys.InvalidateVeterinarians(_cache);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAvailabilityAsync(int availabilityId, string currentUserId, bool isAdmin)
    {
        var availability = await _context.VeterinarianAvailabilities
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == availabilityId);

        if (availability is null)
        {
            return ServiceResult.Fail(ServiceErrorCode.NotFound, "Müsaitlik kaydı bulunamadı.");
        }

        if (!isAdmin && availability.Veterinarian?.UserId != currentUserId)
        {
            return ServiceResult.Fail(ServiceErrorCode.Forbidden, "Bu müsaitlik kaydını silme yetkiniz yok.");
        }

        _context.VeterinarianAvailabilities.Remove(availability);
        await _context.SaveChangesAsync();
        CacheKeys.InvalidateVeterinarians(_cache);
        return ServiceResult.Ok();
    }

    public async Task<List<Specialization>> GetSpecializationsAsync()
    {
        if (_cache.TryGetValue(CacheKeys.Specializations, out List<Specialization>? cached) && cached is not null)
        {
            return cached;
        }

        var list = await _context.Specializations
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .ToListAsync();

        _cache.Set(CacheKeys.Specializations, list, new MemoryCacheEntryOptions
        {
            SlidingExpiration = TimeSpan.FromMinutes(5)
        });

        return list;
    }

    public async Task<Specialization?> GetSpecializationByIdAsync(int id)
    {
        return await _context.Specializations.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task<ServiceResult<Specialization>> CreateSpecializationAsync(Specialization specialization)
    {
        var name = specialization.Name.Trim();
        if (await _context.Specializations.AnyAsync(s => s.Name.ToLower() == name.ToLower()))
        {
            return ServiceResult<Specialization>.Fail(ServiceErrorCode.Conflict, "Bu isimde bir uzmanlık alanı zaten mevcut.");
        }

        specialization.Name = name;
        specialization.Description = specialization.Description?.Trim();
        _context.Specializations.Add(specialization);
        await _context.SaveChangesAsync();
        CacheKeys.InvalidateSpecializations(_cache);
        return ServiceResult<Specialization>.Ok(specialization);
    }

    public async Task<ServiceResult<Specialization>> UpdateSpecializationAsync(Specialization specialization)
    {
        var existing = await _context.Specializations.FindAsync(specialization.Id);
        if (existing is null)
        {
            return ServiceResult<Specialization>.Fail(ServiceErrorCode.NotFound, "Uzmanlık alanı bulunamadı.");
        }

        var name = specialization.Name.Trim();
        if (await _context.Specializations.AnyAsync(s => s.Id != specialization.Id && s.Name.ToLower() == name.ToLower()))
        {
            return ServiceResult<Specialization>.Fail(ServiceErrorCode.Conflict, "Bu isimde başka bir uzmanlık alanı zaten mevcut.");
        }

        existing.Name = name;
        existing.Description = specialization.Description?.Trim();
        await _context.SaveChangesAsync();
        CacheKeys.InvalidateSpecializations(_cache);
        return ServiceResult<Specialization>.Ok(existing);
    }

    public async Task<ServiceResult> DeleteSpecializationAsync(int id)
    {
        var existing = await _context.Specializations.FindAsync(id);
        if (existing is null)
        {
            return ServiceResult.Fail(ServiceErrorCode.NotFound, "Uzmanlık alanı bulunamadı.");
        }

        _context.Specializations.Remove(existing);
        await _context.SaveChangesAsync();
        CacheKeys.InvalidateSpecializations(_cache);
        return ServiceResult.Ok();
    }

    private static VeterinarianDto MapToDto(Veterinarian v)
    {
        var orderedDays = new[]
        {
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
            DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
        };

        return new VeterinarianDto
        {
            Id = v.Id,
            FullName = v.User?.FullName ?? string.Empty,
            Title = v.Title,
            Bio = v.Bio,
            ClinicId = v.ClinicId,
            ClinicName = v.Clinic?.Name ?? string.Empty,
            IsActive = v.IsActive,
            Specializations = v.Specializations
                .Where(vs => vs.Specialization != null)
                .Select(vs => vs.Specialization!.Name)
                .OrderBy(n => n)
                .ToList(),
            Services = v.Services
                .Where(vs => vs.Service != null && vs.Service.IsActive)
                .Select(vs => new ServiceDto
                {
                    Id = vs.Service!.Id,
                    ClinicId = vs.Service.ClinicId,
                    ClinicName = v.Clinic?.Name ?? string.Empty,
                    Name = vs.Service.Name,
                    Description = vs.Service.Description,
                    DurationMinutes = vs.Service.DurationMinutes,
                    Price = vs.Service.Price,
                    IsActive = vs.Service.IsActive
                })
                .OrderBy(s => s.Name)
                .ToList(),
            Availabilities = v.Availabilities
                .Where(a => a.IsAvailable)
                .OrderBy(a => Array.IndexOf(orderedDays, a.DayOfWeek))
                .ThenBy(a => a.StartTime)
                .Select(a => new VeterinarianAvailabilityDto
                {
                    Id = a.Id,
                    DayOfWeek = a.DayOfWeek,
                    DayName = TurkishDisplayHelper.GetDayName(a.DayOfWeek),
                    StartTime = a.StartTime.ToString("HH:mm"),
                    EndTime = a.EndTime.ToString("HH:mm"),
                    IsAvailable = a.IsAvailable
                })
                .ToList()
        };
    }
}

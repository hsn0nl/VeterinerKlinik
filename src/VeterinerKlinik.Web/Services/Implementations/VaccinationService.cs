using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Dtos;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Services.Common;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Services.Implementations;

public class VaccinationService : IVaccinationService
{
    private readonly ApplicationDbContext _context;

    public VaccinationService(ApplicationDbContext context)
    {
        _context = context;
    }

    private static readonly Expression<Func<VaccinationRecord, VaccinationDto>> VaccinationDtoProjection = v => new VaccinationDto
    {
        Id = v.Id,
        PetId = v.PetId,
        PetName = v.Pet != null ? v.Pet.Name : string.Empty,
        VaccineName = v.VaccineName,
        DateAdministered = v.DateAdministered,
        NextDueDate = v.NextDueDate,
        Notes = v.Notes,
        VeterinarianId = v.VeterinarianId,
        VeterinarianName = v.Veterinarian == null
            ? null
            : (v.Veterinarian.Title + " " + (v.Veterinarian.User != null ? v.Veterinarian.User.FullName : string.Empty)).Trim()
    };

    public async Task<List<VaccinationDto>> GetVaccinationsForUserAsync(string currentUserId, bool isAdmin, bool isVet)
    {
        var query = _context.VaccinationRecords
            .AsNoTracking()
            .AsQueryable();

        if (!isAdmin && !isVet)
        {
            query = query.Where(v => v.Pet != null && v.Pet.OwnerId == currentUserId);
        }

        return await query
            .OrderByDescending(v => v.DateAdministered)
            .Select(VaccinationDtoProjection)
            .ToListAsync();
    }

    public async Task<PagedResult<VaccinationDto>> GetPagedVaccinationsAsync(
        string currentUserId,
        bool isAdmin,
        bool isVet,
        int page = 1,
        int pageSize = 20,
        string? filter = null,
        string? search = null,
        int maxPageSize = 100)
    {
        var (normalizedPage, normalizedSize) = PagedResult<VaccinationDto>.NormalizePage(page, pageSize, defaultSize: 20, maxSize: maxPageSize);
        var today = DateOnly.FromDateTime(DateTime.Today);

        var query = _context.VaccinationRecords
            .AsNoTracking()
            .AsQueryable();

        if (!isAdmin && !isVet)
        {
            query = query.Where(v => v.Pet != null && v.Pet.OwnerId == currentUserId);
        }

        switch (filter?.Trim().ToLowerInvariant())
        {
            case "overdue":
                query = query.Where(v => v.NextDueDate.HasValue && v.NextDueDate.Value < today);
                break;
            case "upcoming":
                query = query.Where(v => v.NextDueDate.HasValue && v.NextDueDate.Value >= today);
                break;
            case "single":
                query = query.Where(v => !v.NextDueDate.HasValue);
                break;
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(v =>
                (v.Pet != null && EF.Functions.ILike(v.Pet.Name, pattern))
                || EF.Functions.ILike(v.VaccineName, pattern)
                || (v.Notes != null && EF.Functions.ILike(v.Notes, pattern))
                || (v.Veterinarian != null && v.Veterinarian.User != null && EF.Functions.ILike(v.Veterinarian.User.FullName, pattern)));
        }

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderByDescending(v => v.DateAdministered)
            .Skip((normalizedPage - 1) * normalizedSize)
            .Take(normalizedSize)
            .Select(VaccinationDtoProjection)
            .ToListAsync();

        return new PagedResult<VaccinationDto>
        {
            Items = items,
            Page = normalizedPage,
            PageSize = normalizedSize,
            TotalCount = totalCount
        };
    }

    public async Task<ServiceResult<VaccinationDto>> GetVaccinationByIdAsync(int id, string currentUserId, bool isAdmin, bool isVet)
    {
        var record = await _context.VaccinationRecords
            .AsNoTracking()
            .Where(v => v.Id == id)
            .Select(v => new
            {
                OwnerId = v.Pet != null ? v.Pet.OwnerId : null,
                Dto = new VaccinationDto
                {
                    Id = v.Id,
                    PetId = v.PetId,
                    PetName = v.Pet != null ? v.Pet.Name : string.Empty,
                    VaccineName = v.VaccineName,
                    DateAdministered = v.DateAdministered,
                    NextDueDate = v.NextDueDate,
                    Notes = v.Notes,
                    VeterinarianId = v.VeterinarianId,
                    VeterinarianName = v.Veterinarian == null
                        ? null
                        : (v.Veterinarian.Title + " " + (v.Veterinarian.User != null ? v.Veterinarian.User.FullName : string.Empty)).Trim()
                }
            })
            .FirstOrDefaultAsync();

        if (record is null)
        {
            return ServiceResult<VaccinationDto>.Fail(ServiceErrorCode.NotFound, "Aşı kaydı bulunamadı.");
        }

        if (!isAdmin && !isVet && record.OwnerId != currentUserId)
        {
            return ServiceResult<VaccinationDto>.Fail(ServiceErrorCode.Forbidden, "Başka bir üyeye ait aşı kaydına erişemezsiniz.");
        }

        return ServiceResult<VaccinationDto>.Ok(record.Dto);
    }

    public async Task<ServiceResult<PetVaccinationSummaryDto>> GetPetVaccinationSummaryAsync(int petId, string currentUserId, bool isAdmin, bool isVet)
    {
        var pet = await _context.Pets
            .AsNoTracking()
            .Where(p => p.Id == petId)
            .Select(p => new { p.Id, p.OwnerId, p.Name, p.Species, p.Breed })
            .FirstOrDefaultAsync();

        if (pet is null)
        {
            return ServiceResult<PetVaccinationSummaryDto>.Fail(ServiceErrorCode.NotFound, "Evcil hayvan bulunamadı.");
        }

        if (!isAdmin && !isVet && pet.OwnerId != currentUserId)
        {
            return ServiceResult<PetVaccinationSummaryDto>.Fail(ServiceErrorCode.Forbidden, "Başka bir üyeye ait evcil hayvanın aşı geçmişini göremezsiniz.");
        }

        var records = await _context.VaccinationRecords
            .AsNoTracking()
            .Where(v => v.PetId == pet.Id)
            .OrderByDescending(v => v.DateAdministered)
            .Select(VaccinationDtoProjection)
            .ToListAsync();

        return ServiceResult<PetVaccinationSummaryDto>.Ok(BuildSummaryFromProjected(pet.Id, pet.Name, pet.Species, pet.Breed, records));
    }

    public async Task<ServiceResult<PetVaccinationSummaryDto>> GetPetVaccinationSummaryByNameAsync(string petName, string currentUserId)
    {
        if (string.IsNullOrWhiteSpace(petName))
        {
            return ServiceResult<PetVaccinationSummaryDto>.Fail(ServiceErrorCode.ValidationError, "Evcil hayvan adı boş olamaz.");
        }

        var normalized = petName.Trim().ToLower();
        var pet = await _context.Pets
            .AsNoTracking()
            .Where(p => p.OwnerId == currentUserId && p.Name.ToLower() == normalized)
            .Select(p => new { p.Id, p.Name, p.Species, p.Breed })
            .FirstOrDefaultAsync();

        if (pet is null)
        {
            return ServiceResult<PetVaccinationSummaryDto>.Fail(ServiceErrorCode.NotFound, $"Hesabınızda '{petName.Trim()}' adında bir evcil hayvan bulunamadı.");
        }

        var records = await _context.VaccinationRecords
            .AsNoTracking()
            .Where(v => v.PetId == pet.Id)
            .OrderByDescending(v => v.DateAdministered)
            .Select(VaccinationDtoProjection)
            .ToListAsync();

        return ServiceResult<PetVaccinationSummaryDto>.Ok(BuildSummaryFromProjected(pet.Id, pet.Name, pet.Species, pet.Breed, records));
    }

    public async Task<ServiceResult<VaccinationDto>> CreateVaccinationAsync(
        int petId,
        string vaccineName,
        DateOnly dateAdministered,
        DateOnly? nextDueDate,
        string? notes,
        int? veterinarianId,
        string currentUserId,
        bool isAdmin,
        bool isVet)
    {
        var pet = await _context.Pets.FindAsync(petId);
        if (pet is null)
        {
            return ServiceResult<VaccinationDto>.Fail(ServiceErrorCode.NotFound, "Evcil hayvan bulunamadı.");
        }

        if (!isAdmin && !isVet && pet.OwnerId != currentUserId)
        {
            return ServiceResult<VaccinationDto>.Fail(ServiceErrorCode.Forbidden, "Başka bir üyeye ait hayvana aşı kaydı ekleyemezsiniz.");
        }

        if (nextDueDate.HasValue && nextDueDate.Value <= dateAdministered)
        {
            return ServiceResult<VaccinationDto>.Fail(ServiceErrorCode.ValidationError, "Bir sonraki doz tarihi, yapıldığı tarihten sonra olmalıdır.");
        }

        if (veterinarianId.HasValue && !await _context.Veterinarians.AnyAsync(v => v.Id == veterinarianId.Value))
        {
            return ServiceResult<VaccinationDto>.Fail(ServiceErrorCode.ValidationError, "Seçilen veteriner hekim bulunamadı.");
        }

        var record = new VaccinationRecord
        {
            PetId = petId,
            VaccineName = vaccineName.Trim(),
            DateAdministered = dateAdministered,
            NextDueDate = nextDueDate,
            Notes = notes?.Trim(),
            VeterinarianId = veterinarianId
        };

        _context.VaccinationRecords.Add(record);
        await _context.SaveChangesAsync();

        var created = await _context.VaccinationRecords
            .AsNoTracking()
            .Where(v => v.Id == record.Id)
            .Select(VaccinationDtoProjection)
            .FirstAsync();

        return ServiceResult<VaccinationDto>.Ok(created);
    }

    public async Task<ServiceResult<VaccinationDto>> UpdateVaccinationAsync(
        int id,
        int petId,
        string vaccineName,
        DateOnly dateAdministered,
        DateOnly? nextDueDate,
        string? notes,
        int? veterinarianId,
        string currentUserId,
        bool isAdmin,
        bool isVet)
    {
        var record = await _context.VaccinationRecords
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (record is null)
        {
            return ServiceResult<VaccinationDto>.Fail(ServiceErrorCode.NotFound, "Aşı kaydı bulunamadı.");
        }

        if (!isAdmin && !isVet && record.Pet?.OwnerId != currentUserId)
        {
            return ServiceResult<VaccinationDto>.Fail(ServiceErrorCode.Forbidden, "Başka bir üyeye ait aşı kaydını güncelleyemezsiniz.");
        }

        var targetPet = await _context.Pets.FindAsync(petId);
        if (targetPet is null)
        {
            return ServiceResult<VaccinationDto>.Fail(ServiceErrorCode.NotFound, "Seçilen evcil hayvan bulunamadı.");
        }

        if (!isAdmin && !isVet && targetPet.OwnerId != currentUserId)
        {
            return ServiceResult<VaccinationDto>.Fail(ServiceErrorCode.Forbidden, "Başka bir üyeye ait hayvana kayıt taşıyamazsınız.");
        }

        if (nextDueDate.HasValue && nextDueDate.Value <= dateAdministered)
        {
            return ServiceResult<VaccinationDto>.Fail(ServiceErrorCode.ValidationError, "Bir sonraki doz tarihi, yapıldığı tarihten sonra olmalıdır.");
        }

        record.PetId = petId;
        record.VaccineName = vaccineName.Trim();
        record.DateAdministered = dateAdministered;
        record.NextDueDate = nextDueDate;
        record.Notes = notes?.Trim();
        record.VeterinarianId = veterinarianId;

        await _context.SaveChangesAsync();

        var updated = await _context.VaccinationRecords
            .AsNoTracking()
            .Where(v => v.Id == record.Id)
            .Select(VaccinationDtoProjection)
            .FirstAsync();

        return ServiceResult<VaccinationDto>.Ok(updated);
    }

    public async Task<ServiceResult> DeleteVaccinationAsync(int id, string currentUserId, bool isAdmin, bool isVet)
    {
        var record = await _context.VaccinationRecords
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (record is null)
        {
            return ServiceResult.Fail(ServiceErrorCode.NotFound, "Aşı kaydı bulunamadı.");
        }

        if (!isAdmin && !isVet && record.Pet?.OwnerId != currentUserId)
        {
            return ServiceResult.Fail(ServiceErrorCode.Forbidden, "Başka bir üyeye ait aşı kaydını silemezsiniz.");
        }

        _context.VaccinationRecords.Remove(record);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    private static PetVaccinationSummaryDto BuildSummaryFromProjected(
        int petId,
        string petName,
        string species,
        string breed,
        List<VaccinationDto> records)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        return new PetVaccinationSummaryDto
        {
            PetId = petId,
            PetName = petName,
            Species = species,
            Breed = breed,
            PastVaccinations = records,
            UpcomingVaccinations = records
                .Where(v => v.NextDueDate.HasValue && v.NextDueDate.Value >= today)
                .OrderBy(v => v.NextDueDate)
                .ToList()
        };
    }
}

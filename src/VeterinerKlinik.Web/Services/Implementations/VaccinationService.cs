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

    public async Task<List<VaccinationDto>> GetVaccinationsForUserAsync(string currentUserId, bool isAdmin, bool isVet)
    {
        var query = _context.VaccinationRecords
            .AsNoTracking()
            .Include(v => v.Pet)
            .Include(v => v.Veterinarian).ThenInclude(vet => vet!.User)
            .AsQueryable();

        if (!isAdmin && !isVet)
        {
            query = query.Where(v => v.Pet != null && v.Pet.OwnerId == currentUserId);
        }

        var records = await query
            .OrderByDescending(v => v.DateAdministered)
            .ToListAsync();

        return records.Select(MapToDto).ToList();
    }

    public async Task<ServiceResult<VaccinationDto>> GetVaccinationByIdAsync(int id, string currentUserId, bool isAdmin, bool isVet)
    {
        var record = await _context.VaccinationRecords
            .AsNoTracking()
            .Include(v => v.Pet)
            .Include(v => v.Veterinarian).ThenInclude(vet => vet!.User)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (record is null)
        {
            return ServiceResult<VaccinationDto>.Fail(ServiceErrorCode.NotFound, "Aşı kaydı bulunamadı.");
        }

        if (!isAdmin && !isVet && record.Pet?.OwnerId != currentUserId)
        {
            return ServiceResult<VaccinationDto>.Fail(ServiceErrorCode.Forbidden, "Başka bir üyeye ait aşı kaydına erişemezsiniz.");
        }

        return ServiceResult<VaccinationDto>.Ok(MapToDto(record));
    }

    public async Task<ServiceResult<PetVaccinationSummaryDto>> GetPetVaccinationSummaryAsync(int petId, string currentUserId, bool isAdmin, bool isVet)
    {
        var pet = await _context.Pets
            .AsNoTracking()
            .Include(p => p.VaccinationRecords)
                .ThenInclude(v => v.Veterinarian)
                    .ThenInclude(vet => vet!.User)
            .FirstOrDefaultAsync(p => p.Id == petId);

        if (pet is null)
        {
            return ServiceResult<PetVaccinationSummaryDto>.Fail(ServiceErrorCode.NotFound, "Evcil hayvan bulunamadı.");
        }

        if (!isAdmin && !isVet && pet.OwnerId != currentUserId)
        {
            return ServiceResult<PetVaccinationSummaryDto>.Fail(ServiceErrorCode.Forbidden, "Başka bir üyeye ait evcil hayvanın aşı geçmişini göremezsiniz.");
        }

        return ServiceResult<PetVaccinationSummaryDto>.Ok(BuildSummary(pet));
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
            .Include(p => p.VaccinationRecords)
                .ThenInclude(v => v.Veterinarian)
                    .ThenInclude(vet => vet!.User)
            .FirstOrDefaultAsync(p => p.OwnerId == currentUserId && p.Name.ToLower() == normalized);

        if (pet is null)
        {
            return ServiceResult<PetVaccinationSummaryDto>.Fail(ServiceErrorCode.NotFound, $"Hesabınızda '{petName.Trim()}' adında bir evcil hayvan bulunamadı.");
        }

        return ServiceResult<PetVaccinationSummaryDto>.Ok(BuildSummary(pet));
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
            .Include(v => v.Pet)
            .Include(v => v.Veterinarian).ThenInclude(vet => vet!.User)
            .FirstAsync(v => v.Id == record.Id);

        return ServiceResult<VaccinationDto>.Ok(MapToDto(created));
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
            .Include(v => v.Pet)
            .Include(v => v.Veterinarian).ThenInclude(vet => vet!.User)
            .FirstAsync(v => v.Id == record.Id);

        return ServiceResult<VaccinationDto>.Ok(MapToDto(updated));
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

    private static PetVaccinationSummaryDto BuildSummary(Pet pet)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var mapped = pet.VaccinationRecords
            .Select(r =>
            {
                r.Pet = pet;
                return MapToDto(r);
            })
            .ToList();

        return new PetVaccinationSummaryDto
        {
            PetId = pet.Id,
            PetName = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            PastVaccinations = mapped
                .OrderByDescending(v => v.DateAdministered)
                .ToList(),
            UpcomingVaccinations = mapped
                .Where(v => v.NextDueDate.HasValue && v.NextDueDate.Value >= today)
                .OrderBy(v => v.NextDueDate)
                .ToList()
        };
    }

    private static VaccinationDto MapToDto(VaccinationRecord r) => new()
    {
        Id = r.Id,
        PetId = r.PetId,
        PetName = r.Pet?.Name ?? string.Empty,
        VaccineName = r.VaccineName,
        DateAdministered = r.DateAdministered,
        NextDueDate = r.NextDueDate,
        Notes = r.Notes,
        VeterinarianId = r.VeterinarianId,
        VeterinarianName = r.Veterinarian is null
            ? null
            : $"{r.Veterinarian.Title} {r.Veterinarian.User?.FullName}".Trim()
    };
}

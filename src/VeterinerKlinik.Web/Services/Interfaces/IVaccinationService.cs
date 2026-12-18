using VeterinerKlinik.Web.Models.Dtos;
using VeterinerKlinik.Web.Services.Common;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IVaccinationService
{
    Task<List<VaccinationDto>> GetVaccinationsForUserAsync(string currentUserId, bool isAdmin, bool isVet);
    Task<PagedResult<VaccinationDto>> GetPagedVaccinationsAsync(string currentUserId, bool isAdmin, bool isVet, int page = 1, int pageSize = 20, string? filter = null, string? search = null, int maxPageSize = 100);
    Task<ServiceResult<VaccinationDto>> GetVaccinationByIdAsync(int id, string currentUserId, bool isAdmin, bool isVet);
    Task<ServiceResult<PetVaccinationSummaryDto>> GetPetVaccinationSummaryAsync(int petId, string currentUserId, bool isAdmin, bool isVet);
    Task<ServiceResult<PetVaccinationSummaryDto>> GetPetVaccinationSummaryByNameAsync(string petName, string currentUserId);
    Task<ServiceResult<VaccinationDto>> CreateVaccinationAsync(int petId, string vaccineName, DateOnly dateAdministered, DateOnly? nextDueDate, string? notes, int? veterinarianId, string currentUserId, bool isAdmin, bool isVet);
    Task<ServiceResult<VaccinationDto>> UpdateVaccinationAsync(int id, int petId, string vaccineName, DateOnly dateAdministered, DateOnly? nextDueDate, string? notes, int? veterinarianId, string currentUserId, bool isAdmin, bool isVet);
    Task<ServiceResult> DeleteVaccinationAsync(int id, string currentUserId, bool isAdmin, bool isVet);
}

using VeterinerKlinik.Web.Models.Dtos;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Services.Common;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IVeterinarianService
{
    Task<List<VeterinarianDto>> GetVeterinariansAsync(int? clinicId = null, int? specializationId = null, int? serviceId = null, bool onlyActive = true, int? take = null);
    Task<VeterinarianDto?> GetVeterinarianByIdAsync(int id);
    Task<VeterinarianDto?> GetVeterinarianByUserIdAsync(string userId);

    Task<ServiceResult<int>> CreateVeterinarianAsync(
        string fullName,
        string email,
        string password,
        int clinicId,
        string title,
        string? bio,
        List<int> specializationIds,
        List<int> serviceIds);

    Task<ServiceResult> UpdateVeterinarianAsync(
        int id,
        string fullName,
        int clinicId,
        string title,
        string? bio,
        bool isActive,
        List<int> specializationIds,
        List<int> serviceIds);

    Task<ServiceResult> DeleteVeterinarianAsync(int id);

    Task<ServiceResult<List<VeterinarianAvailabilityDto>>> GetAvailabilitiesAsync(int veterinarianId);
    Task<ServiceResult> AddAvailabilityAsync(int veterinarianId, DayOfWeek dayOfWeek, TimeOnly startTime, TimeOnly endTime, string currentUserId, bool isAdmin);
    Task<ServiceResult> UpdateAvailabilityAsync(int availabilityId, DayOfWeek dayOfWeek, TimeOnly startTime, TimeOnly endTime, bool isAvailable, string currentUserId, bool isAdmin);
    Task<ServiceResult> DeleteAvailabilityAsync(int availabilityId, string currentUserId, bool isAdmin);

    Task<List<Specialization>> GetSpecializationsAsync();
    Task<Specialization?> GetSpecializationByIdAsync(int id);
    Task<ServiceResult<Specialization>> CreateSpecializationAsync(Specialization specialization);
    Task<ServiceResult<Specialization>> UpdateSpecializationAsync(Specialization specialization);
    Task<ServiceResult> DeleteSpecializationAsync(int id);
}

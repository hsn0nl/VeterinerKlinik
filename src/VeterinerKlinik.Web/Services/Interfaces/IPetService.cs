using Microsoft.AspNetCore.Http;
using VeterinerKlinik.Web.Models.Dtos;
using VeterinerKlinik.Web.Services.Common;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IPetService
{
    Task<List<PetDto>> GetPetsForUserAsync(string userId);
    Task<List<PetDto>> GetAllPetsAsync();
    Task<ServiceResult<PetDto>> GetPetByIdAsync(int petId, string currentUserId, bool isAdmin, bool isVet);
    Task<ServiceResult<PetDto>> CreatePetAsync(string ownerId, string name, string species, string breed, DateOnly birthDate, decimal weightKg, IFormFile? photo);
    Task<ServiceResult<PetDto>> UpdatePetAsync(int petId, string name, string species, string breed, DateOnly birthDate, decimal weightKg, IFormFile? photo, bool removePhoto, string currentUserId, bool isAdmin);
    Task<ServiceResult> DeletePetAsync(int petId, string currentUserId, bool isAdmin);
}

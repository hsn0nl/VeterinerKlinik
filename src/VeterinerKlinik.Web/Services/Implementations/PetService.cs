using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Dtos;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Services.Common;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Services.Implementations;

public class PetService : IPetService
{
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private const long MaxPhotoSizeBytes = 3 * 1024 * 1024; // 3 MB

    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _env;

    public PetService(ApplicationDbContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    public async Task<List<PetDto>> GetPetsForUserAsync(string userId)
    {
        return await _context.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .Where(p => p.OwnerId == userId)
            .OrderBy(p => p.Name)
            .Select(p => MapToDto(p))
            .ToListAsync();
    }

    public async Task<List<PetDto>> GetAllPetsAsync()
    {
        return await _context.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .OrderBy(p => p.Owner!.FullName)
            .ThenBy(p => p.Name)
            .Select(p => MapToDto(p))
            .ToListAsync();
    }

    public async Task<ServiceResult<PetDto>> GetPetByIdAsync(int petId, string currentUserId, bool isAdmin, bool isVet)
    {
        var pet = await _context.Pets
            .AsNoTracking()
            .Include(p => p.Owner)
            .FirstOrDefaultAsync(p => p.Id == petId);

        if (pet is null)
        {
            return ServiceResult<PetDto>.Fail(ServiceErrorCode.NotFound, "Evcil hayvan bulunamadı.");
        }

        if (!isAdmin && !isVet && pet.OwnerId != currentUserId)
        {
            return ServiceResult<PetDto>.Fail(ServiceErrorCode.Forbidden, "Başka bir üyeye ait evcil hayvan kaydına erişemezsiniz.");
        }

        return ServiceResult<PetDto>.Ok(MapToDto(pet));
    }

    public async Task<ServiceResult<PetDto>> CreatePetAsync(
        string ownerId,
        string name,
        string species,
        string breed,
        DateOnly birthDate,
        decimal weightKg,
        IFormFile? photo)
    {
        if (birthDate > DateOnly.FromDateTime(DateTime.Today))
        {
            return ServiceResult<PetDto>.Fail(ServiceErrorCode.ValidationError, "Doğum tarihi bugünden ileri bir tarih olamaz.");
        }

        var ownerExists = await _context.Users.AnyAsync(u => u.Id == ownerId);
        if (!ownerExists)
        {
            return ServiceResult<PetDto>.Fail(ServiceErrorCode.ValidationError, "Hayvan sahibi bulunamadı.");
        }

        string? savedPhotoPath = null;
        if (photo is not null && photo.Length > 0)
        {
            var uploadResult = await SavePhotoAsync(photo);
            if (!uploadResult.Success)
            {
                return ServiceResult<PetDto>.Fail(uploadResult.ErrorCode, uploadResult.ErrorMessage!);
            }
            savedPhotoPath = uploadResult.Data;
        }

        var pet = new Pet
        {
            OwnerId = ownerId,
            Name = name.Trim(),
            Species = species.Trim(),
            Breed = breed.Trim(),
            BirthDate = birthDate,
            WeightKg = weightKg,
            PhotoPath = savedPhotoPath,
            CreatedAt = DateTime.UtcNow
        };

        _context.Pets.Add(pet);
        await _context.SaveChangesAsync();

        var created = await _context.Pets.AsNoTracking().Include(p => p.Owner).FirstAsync(p => p.Id == pet.Id);
        return ServiceResult<PetDto>.Ok(MapToDto(created));
    }

    public async Task<ServiceResult<PetDto>> UpdatePetAsync(
        int petId,
        string name,
        string species,
        string breed,
        DateOnly birthDate,
        decimal weightKg,
        IFormFile? photo,
        bool removePhoto,
        string currentUserId,
        bool isAdmin)
    {
        var pet = await _context.Pets.Include(p => p.Owner).FirstOrDefaultAsync(p => p.Id == petId);
        if (pet is null)
        {
            return ServiceResult<PetDto>.Fail(ServiceErrorCode.NotFound, "Evcil hayvan bulunamadı.");
        }

        if (!isAdmin && pet.OwnerId != currentUserId)
        {
            return ServiceResult<PetDto>.Fail(ServiceErrorCode.Forbidden, "Başka bir üyeye ait evcil hayvan kaydını düzenleyemezsiniz.");
        }

        if (birthDate > DateOnly.FromDateTime(DateTime.Today))
        {
            return ServiceResult<PetDto>.Fail(ServiceErrorCode.ValidationError, "Doğum tarihi bugünden ileri bir tarih olamaz.");
        }

        if (photo is not null && photo.Length > 0)
        {
            var uploadResult = await SavePhotoAsync(photo);
            if (!uploadResult.Success)
            {
                return ServiceResult<PetDto>.Fail(uploadResult.ErrorCode, uploadResult.ErrorMessage!);
            }

            DeletePhysicalPhoto(pet.PhotoPath);
            pet.PhotoPath = uploadResult.Data;
        }
        else if (removePhoto && !string.IsNullOrEmpty(pet.PhotoPath))
        {
            DeletePhysicalPhoto(pet.PhotoPath);
            pet.PhotoPath = null;
        }

        pet.Name = name.Trim();
        pet.Species = species.Trim();
        pet.Breed = breed.Trim();
        pet.BirthDate = birthDate;
        pet.WeightKg = weightKg;

        await _context.SaveChangesAsync();
        return ServiceResult<PetDto>.Ok(MapToDto(pet));
    }

    public async Task<ServiceResult> DeletePetAsync(int petId, string currentUserId, bool isAdmin)
    {
        var pet = await _context.Pets.FindAsync(petId);
        if (pet is null)
        {
            return ServiceResult.Fail(ServiceErrorCode.NotFound, "Evcil hayvan bulunamadı.");
        }

        if (!isAdmin && pet.OwnerId != currentUserId)
        {
            return ServiceResult.Fail(ServiceErrorCode.Forbidden, "Başka bir üyeye ait evcil hayvan kaydını silemezsiniz.");
        }

        DeletePhysicalPhoto(pet.PhotoPath);
        _context.Pets.Remove(pet);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    private async Task<ServiceResult<string>> SavePhotoAsync(IFormFile file)
    {
        if (file.Length > MaxPhotoSizeBytes)
        {
            return ServiceResult<string>.Fail(ServiceErrorCode.ValidationError, "Fotoğraf boyutu en fazla 3 MB olabilir.");
        }

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
        {
            return ServiceResult<string>.Fail(ServiceErrorCode.ValidationError, "Yalnızca .jpg, .jpeg, .png veya .webp uzantılı fotoğraflar yüklenebilir.");
        }

        var uploadsDir = Path.Combine(_env.WebRootPath, "uploads", "pets");
        Directory.CreateDirectory(uploadsDir);

        var fileName = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(uploadsDir, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        return ServiceResult<string>.Ok($"/uploads/pets/{fileName}");
    }

    private void DeletePhysicalPhoto(string? photoPath)
    {
        if (string.IsNullOrWhiteSpace(photoPath) || !photoPath.StartsWith("/uploads/pets/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var relativePath = photoPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.Combine(_env.WebRootPath, relativePath);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }

    private static PetDto MapToDto(Pet p) => new()
    {
        Id = p.Id,
        OwnerId = p.OwnerId,
        OwnerName = p.Owner?.FullName ?? string.Empty,
        Name = p.Name,
        Species = p.Species,
        Breed = p.Breed,
        BirthDate = p.BirthDate,
        WeightKg = p.WeightKg,
        PhotoPath = p.PhotoPath
    };
}

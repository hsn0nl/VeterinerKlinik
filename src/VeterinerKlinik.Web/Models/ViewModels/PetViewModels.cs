using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using VeterinerKlinik.Web.Models.Dtos;

namespace VeterinerKlinik.Web.Models.ViewModels;

public class PetFormViewModel
{
    public int Id { get; set; }

    [Display(Name = "Hayvan Sahibi")]
    public string? OwnerId { get; set; }

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [MaxLength(100, ErrorMessage = "Ad en fazla 100 karakter olabilir.")]
    [Display(Name = "Ad")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [MaxLength(60, ErrorMessage = "Tür en fazla 60 karakter olabilir.")]
    [Display(Name = "Tür (Kedi, Köpek, Kuş vb.)")]
    public string Species { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk zorunludur.")]
    [MaxLength(80, ErrorMessage = "Irk en fazla 80 karakter olabilir.")]
    [Display(Name = "Irk")]
    public string Breed { get; set; } = string.Empty;

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly BirthDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddYears(-1));

    [Required(ErrorMessage = "Kilo bilgisi zorunludur.")]
    [Range(0.1, 200, ErrorMessage = "Kilo 0.1 ile 200 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal WeightKg { get; set; }

    [Display(Name = "Fotoğraf (İsteğe Bağlı)")]
    public IFormFile? Photo { get; set; }

    public string? ExistingPhotoPath { get; set; }

    [Display(Name = "Mevcut Fotoğrafı Kaldır")]
    public bool RemovePhoto { get; set; }
}

public class PetDetailsViewModel
{
    public PetDto Pet { get; set; } = null!;
    public PetVaccinationSummaryDto VaccinationSummary { get; set; } = null!;
    public List<AppointmentDto> Appointments { get; set; } = [];
}

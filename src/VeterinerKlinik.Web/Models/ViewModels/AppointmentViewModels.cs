using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Web.Models.ViewModels;

public class AppointmentFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Display(Name = "Hizmet")]
    public int ServiceId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Tarih zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Tarih")]
    public DateOnly AppointmentDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

    [Required(ErrorMessage = "Saat seçimi zorunludur.")]
    [Display(Name = "Randevu Saati")]
    public string AppointmentTime { get; set; } = "10:00";
}

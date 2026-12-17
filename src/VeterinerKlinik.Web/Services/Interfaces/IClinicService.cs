using VeterinerKlinik.Web.Models.Dtos;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Services.Common;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IClinicService
{
    Task<List<ClinicDto>> GetAllClinicsAsync(bool onlyActive = false);
    Task<ClinicDto?> GetClinicByIdAsync(int id);
    Task<ServiceResult<Clinic>> CreateClinicAsync(Clinic clinic);
    Task<ServiceResult<Clinic>> UpdateClinicAsync(Clinic clinic);
    Task<ServiceResult> DeleteClinicAsync(int id);
    Task<ServiceResult> UpdateWorkingHoursAsync(int clinicId, List<ClinicWorkingHour> workingHours);
}

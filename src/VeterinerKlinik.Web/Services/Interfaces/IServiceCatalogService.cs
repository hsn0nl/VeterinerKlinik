using VeterinerKlinik.Web.Models.Dtos;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Services.Common;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IServiceCatalogService
{
    Task<List<ServiceDto>> GetServicesAsync(int? clinicId = null, bool onlyActive = false, int? take = null);
    Task<ServiceDto?> GetServiceByIdAsync(int id);
    Task<ServiceResult<Service>> CreateServiceAsync(Service service);
    Task<ServiceResult<Service>> UpdateServiceAsync(Service service);
    Task<ServiceResult> DeleteServiceAsync(int id);
}

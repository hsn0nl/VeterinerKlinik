using VeterinerKlinik.Web.Models.Dtos;
using VeterinerKlinik.Web.Services.Common;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IAppointmentService
{
    Task<ServiceResult<List<AvailableVetSlotsDto>>> GetAvailableSlotsAsync(int serviceId, DateOnly date);
    Task<List<AppointmentDto>> GetAppointmentsForMemberAsync(string ownerId);
    Task<List<AppointmentDto>> GetAppointmentsForVeterinarianAsync(string vetUserId);
    Task<List<AppointmentDto>> GetAllAppointmentsAsync();
    Task<ServiceResult<AppointmentDto>> GetAppointmentByIdAsync(int id, string currentUserId, bool isAdmin, bool isVet);
    Task<ServiceResult<AppointmentDto>> CreateAppointmentAsync(CreateAppointmentRequest request, string currentUserId, bool isAdmin);
    Task<ServiceResult<AppointmentDto>> UpdateAppointmentAsync(int id, CreateAppointmentRequest request, string currentUserId, bool isAdmin);
    Task<ServiceResult> DeleteOrCancelAppointmentAsync(int id, string currentUserId, bool isAdmin);
    Task<ServiceResult<AppointmentDto>> ApproveAppointmentAsync(int id, string currentUserId, bool isAdmin);
    Task<ServiceResult<AppointmentDto>> RejectAppointmentAsync(int id, string? reason, string currentUserId, bool isAdmin);
    Task<ServiceResult<AppointmentDto>> CompleteAppointmentWithNoteAsync(int id, string examinationNote, string currentUserId, bool isAdmin);
}

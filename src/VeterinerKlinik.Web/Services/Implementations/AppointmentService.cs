using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Dtos;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Services.Common;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Services.Implementations;

public class AppointmentService : IAppointmentService
{
    private static readonly Expression<Func<Appointment, AppointmentDto>> AppointmentDtoProjection = a => new AppointmentDto
    {
        Id = a.Id,
        PetId = a.PetId,
        PetName = a.Pet != null ? a.Pet.Name : string.Empty,
        OwnerId = a.Pet != null ? a.Pet.OwnerId : string.Empty,
        OwnerName = a.Pet != null && a.Pet.Owner != null ? a.Pet.Owner.FullName : string.Empty,
        VeterinarianId = a.VeterinarianId,
        VeterinarianName = a.Veterinarian != null
            ? (a.Veterinarian.Title + " " + (a.Veterinarian.User != null ? a.Veterinarian.User.FullName : string.Empty)).Trim()
            : string.Empty,
        ClinicId = a.Veterinarian != null ? a.Veterinarian.ClinicId : 0,
        ClinicName = a.Veterinarian != null && a.Veterinarian.Clinic != null ? a.Veterinarian.Clinic.Name : string.Empty,
        ServiceId = a.ServiceId,
        ServiceName = a.Service != null ? a.Service.Name : string.Empty,
        StartDateTime = a.StartDateTime,
        EndDateTime = a.EndDateTime,
        DurationMinutes = a.DurationMinutes,
        Fee = a.Fee,
        Status = a.Status,
        RejectionReason = a.RejectionReason,
        ExaminationNote = a.ExaminationNote,
        CreatedAt = a.CreatedAt
    };

    private static readonly AppointmentStatus[] ActiveSlotStatuses =
    [
        AppointmentStatus.Pending,
        AppointmentStatus.Approved,
        AppointmentStatus.Completed
    ];

    private readonly ApplicationDbContext _context;

    public AppointmentService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceResult<List<AvailableVetSlotsDto>>> GetAvailableSlotsAsync(int serviceId, DateOnly date)
    {
        if (date < DateOnly.FromDateTime(DateTime.Today))
        {
            return ServiceResult<List<AvailableVetSlotsDto>>.Fail(
                ServiceErrorCode.ValidationError,
                "Geçmiş bir tarih için uygun randevu saati sorgulanamaz.");
        }

        var service = await _context.Services
            .AsNoTracking()
            .Include(s => s.Clinic)
                .ThenInclude(c => c!.WorkingHours)
            .FirstOrDefaultAsync(s => s.Id == serviceId);

        if (service is null || !service.IsActive || service.Clinic is null || !service.Clinic.IsActive)
        {
            return ServiceResult<List<AvailableVetSlotsDto>>.Fail(
                ServiceErrorCode.NotFound,
                "Seçilen hizmet bulunamadı veya aktif değil.");
        }

        var clinicHours = service.Clinic.WorkingHours.FirstOrDefault(w => w.DayOfWeek == date.DayOfWeek);
        if (clinicHours is null || clinicHours.IsClosed)
        {
            return ServiceResult<List<AvailableVetSlotsDto>>.Ok([]);
        }

        var vets = await _context.Veterinarians
            .AsNoTracking()
            .AsSplitQuery()
            .Where(v => v.IsActive
                        && v.ClinicId == service.ClinicId
                        && v.Services.Any(vs => vs.ServiceId == serviceId))
            .OrderBy(v => v.User!.FullName)
            .Select(v => new
            {
                v.Id,
                v.Title,
                FullName = v.User != null ? v.User.FullName : string.Empty,
                Specializations = v.Specializations
                    .Where(s => s.Specialization != null)
                    .Select(s => s.Specialization!.Name)
                    .ToList(),
                Availabilities = v.Availabilities
                    .Where(a => a.IsAvailable && a.DayOfWeek == date.DayOfWeek)
                    .OrderBy(a => a.StartTime)
                    .Select(a => new { a.StartTime, a.EndTime })
                    .ToList()
            })
            .ToListAsync();

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);
        var vetIds = vets.Select(v => v.Id).ToList();

        var existingAppointments = await _context.Appointments
            .AsNoTracking()
            .Where(a => vetIds.Contains(a.VeterinarianId)
                        && ActiveSlotStatuses.Contains(a.Status)
                        && a.StartDateTime < dayEnd
                        && a.EndDateTime > dayStart)
            .Select(a => new { a.VeterinarianId, a.StartDateTime, a.EndDateTime })
            .ToListAsync();

        var now = DateTime.Now;
        var duration = TimeSpan.FromMinutes(service.DurationMinutes);
        var step = TimeSpan.FromMinutes(30);
        var results = new List<AvailableVetSlotsDto>();

        foreach (var vet in vets)
        {
            if (vet.Availabilities.Count == 0)
            {
                continue;
            }

            var vetAppointments = existingAppointments
                .Where(a => a.VeterinarianId == vet.Id)
                .ToList();

            var slots = new List<TimeSlotDto>();

            foreach (var avail in vet.Availabilities)
            {
                var windowStart = avail.StartTime > clinicHours.OpenTime ? avail.StartTime : clinicHours.OpenTime;
                var windowEnd = avail.EndTime < clinicHours.CloseTime ? avail.EndTime : clinicHours.CloseTime;

                if (windowEnd <= windowStart)
                {
                    continue;
                }

                var current = windowStart;
                while (current.ToTimeSpan() + duration <= windowEnd.ToTimeSpan())
                {
                    var slotStart = date.ToDateTime(current);
                    var slotEnd = slotStart.AddMinutes(service.DurationMinutes);

                    if (slotStart > now)
                    {
                        var hasConflict = vetAppointments.Any(a => slotStart < a.EndDateTime && slotEnd > a.StartDateTime);
                        if (!hasConflict)
                        {
                            slots.Add(new TimeSlotDto
                            {
                                StartTime = slotStart.ToString("HH:mm"),
                                EndTime = slotEnd.ToString("HH:mm"),
                                StartDateTimeIso = slotStart.ToString("yyyy-MM-ddTHH:mm")
                            });
                        }
                    }

                    var nextSpan = current.ToTimeSpan() + step;
                    if (nextSpan >= TimeSpan.FromDays(1))
                    {
                        break;
                    }
                    current = TimeOnly.FromTimeSpan(nextSpan);
                }
            }

            if (slots.Count > 0)
            {
                results.Add(new AvailableVetSlotsDto
                {
                    VeterinarianId = vet.Id,
                    VeterinarianName = $"{vet.Title} {vet.FullName}".Trim(),
                    ClinicName = service.Clinic.Name,
                    ServiceId = service.Id,
                    ServiceName = service.Name,
                    DurationMinutes = service.DurationMinutes,
                    Price = service.Price,
                    Date = date.ToString("yyyy-MM-dd"),
                    Specializations = vet.Specializations,
                    AvailableSlots = slots
                });
            }
        }

        return ServiceResult<List<AvailableVetSlotsDto>>.Ok(results);
    }

    public async Task<List<AppointmentDto>> GetAppointmentsForMemberAsync(string ownerId)
    {
        var items = await _context.Appointments
            .AsNoTracking()
            .Where(a => a.Pet != null && a.Pet.OwnerId == ownerId)
            .OrderByDescending(a => a.StartDateTime)
            .Select(AppointmentDtoProjection)
            .ToListAsync();

        return PopulateStatusText(items);
    }

    public async Task<List<AppointmentDto>> GetAppointmentsForVeterinarianAsync(string vetUserId)
    {
        var items = await _context.Appointments
            .AsNoTracking()
            .Where(a => a.Veterinarian != null && a.Veterinarian.UserId == vetUserId)
            .OrderByDescending(a => a.StartDateTime)
            .Select(AppointmentDtoProjection)
            .ToListAsync();

        return PopulateStatusText(items);
    }

    public async Task<List<AppointmentDto>> GetAllAppointmentsAsync()
    {
        var items = await _context.Appointments
            .AsNoTracking()
            .OrderByDescending(a => a.StartDateTime)
            .Select(AppointmentDtoProjection)
            .ToListAsync();

        return PopulateStatusText(items);
    }

    public async Task<PagedResult<AppointmentDto>> GetPagedAppointmentsAsync(
        int page = 1,
        int pageSize = 20,
        string? ownerId = null,
        string? vetUserId = null,
        AppointmentStatus? status = null,
        string? search = null,
        int maxPageSize = 100)
    {
        var (normalizedPage, normalizedSize) = PagedResult<AppointmentDto>.NormalizePage(page, pageSize, defaultSize: 20, maxSize: maxPageSize);

        var query = _context.Appointments.AsNoTracking().AsQueryable();

        if (!string.IsNullOrEmpty(ownerId))
        {
            query = query.Where(a => a.Pet != null && a.Pet.OwnerId == ownerId);
        }

        if (!string.IsNullOrEmpty(vetUserId))
        {
            query = query.Where(a => a.Veterinarian != null && a.Veterinarian.UserId == vetUserId);
        }

        if (status.HasValue)
        {
            query = query.Where(a => a.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(a =>
                (a.Pet != null && EF.Functions.ILike(a.Pet.Name, pattern))
                || (a.Pet != null && a.Pet.Owner != null && EF.Functions.ILike(a.Pet.Owner.FullName, pattern))
                || (a.Service != null && EF.Functions.ILike(a.Service.Name, pattern))
                || (a.Veterinarian != null && a.Veterinarian.User != null && EF.Functions.ILike(a.Veterinarian.User.FullName, pattern))
                || (a.Veterinarian != null && a.Veterinarian.Clinic != null && EF.Functions.ILike(a.Veterinarian.Clinic.Name, pattern)));
        }

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderByDescending(a => a.StartDateTime)
            .Skip((normalizedPage - 1) * normalizedSize)
            .Take(normalizedSize)
            .Select(AppointmentDtoProjection)
            .ToListAsync();

        return new PagedResult<AppointmentDto>
        {
            Items = PopulateStatusText(items),
            Page = normalizedPage,
            PageSize = normalizedSize,
            TotalCount = totalCount
        };
    }

    public async Task<List<AppointmentDto>> GetAppointmentsForPetAsync(
        int petId,
        string currentUserId,
        bool isAdmin,
        bool isVet,
        int maxCount = 50)
    {
        var query = _context.Appointments
            .AsNoTracking()
            .Where(a => a.PetId == petId);

        if (!isAdmin)
        {
            if (isVet)
            {
                query = query.Where(a => a.Veterinarian != null && a.Veterinarian.UserId == currentUserId);
            }
            else
            {
                query = query.Where(a => a.Pet != null && a.Pet.OwnerId == currentUserId);
            }
        }

        var items = await query
            .OrderByDescending(a => a.StartDateTime)
            .Take(maxCount)
            .Select(AppointmentDtoProjection)
            .ToListAsync();

        return PopulateStatusText(items);
    }

    public async Task<ServiceResult<AppointmentDto>> GetAppointmentByIdAsync(int id, string currentUserId, bool isAdmin, bool isVet)
    {
        var record = await _context.Appointments
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new
            {
                OwnerId = a.Pet != null ? a.Pet.OwnerId : null,
                VetUserId = a.Veterinarian != null ? a.Veterinarian.UserId : null,
                Dto = new AppointmentDto
                {
                    Id = a.Id,
                    PetId = a.PetId,
                    PetName = a.Pet != null ? a.Pet.Name : string.Empty,
                    OwnerId = a.Pet != null ? a.Pet.OwnerId : string.Empty,
                    OwnerName = a.Pet != null && a.Pet.Owner != null ? a.Pet.Owner.FullName : string.Empty,
                    VeterinarianId = a.VeterinarianId,
                    VeterinarianName = a.Veterinarian != null
                        ? (a.Veterinarian.Title + " " + (a.Veterinarian.User != null ? a.Veterinarian.User.FullName : string.Empty)).Trim()
                        : string.Empty,
                    ClinicId = a.Veterinarian != null ? a.Veterinarian.ClinicId : 0,
                    ClinicName = a.Veterinarian != null && a.Veterinarian.Clinic != null ? a.Veterinarian.Clinic.Name : string.Empty,
                    ServiceId = a.ServiceId,
                    ServiceName = a.Service != null ? a.Service.Name : string.Empty,
                    StartDateTime = a.StartDateTime,
                    EndDateTime = a.EndDateTime,
                    DurationMinutes = a.DurationMinutes,
                    Fee = a.Fee,
                    Status = a.Status,
                    RejectionReason = a.RejectionReason,
                    ExaminationNote = a.ExaminationNote,
                    CreatedAt = a.CreatedAt
                }
            })
            .FirstOrDefaultAsync();

        if (record is null)
        {
            return ServiceResult<AppointmentDto>.Fail(ServiceErrorCode.NotFound, "Randevu bulunamadı.");
        }

        var isOwner = record.OwnerId == currentUserId;
        var isAssignedVet = isVet && record.VetUserId == currentUserId;

        if (!isAdmin && !isOwner && !isAssignedVet)
        {
            return ServiceResult<AppointmentDto>.Fail(ServiceErrorCode.Forbidden, "Başka bir üyeye veya hekime ait randevuyu görüntüleyemezsiniz.");
        }

        return ServiceResult<AppointmentDto>.Ok(PopulateStatusText(record.Dto));
    }

    public async Task<ServiceResult<AppointmentDto>> CreateAppointmentAsync(CreateAppointmentRequest request, string currentUserId, bool isAdmin)
    {
        var validation = await ValidateAndPrepareAsync(request, currentUserId, isAdmin, excludeAppointmentId: null);
        if (!validation.Success)
        {
            return ServiceResult<AppointmentDto>.Fail(validation.ErrorCode, validation.ErrorMessage!);
        }

        var (service, start, end) = validation.Data;

        var appointment = new Appointment
        {
            PetId = request.PetId,
            VeterinarianId = request.VeterinarianId,
            ServiceId = request.ServiceId,
            StartDateTime = start,
            EndDateTime = end,
            DurationMinutes = service.DurationMinutes,
            Fee = service.Price,
            Status = AppointmentStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        var created = await _context.Appointments
            .AsNoTracking()
            .Where(a => a.Id == appointment.Id)
            .Select(AppointmentDtoProjection)
            .FirstAsync();
        return ServiceResult<AppointmentDto>.Ok(PopulateStatusText(created));
    }

    public async Task<ServiceResult<AppointmentDto>> UpdateAppointmentAsync(int id, CreateAppointmentRequest request, string currentUserId, bool isAdmin)
    {
        var existing = await _context.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (existing is null)
        {
            return ServiceResult<AppointmentDto>.Fail(ServiceErrorCode.NotFound, "Randevu bulunamadı.");
        }

        if (!isAdmin && existing.Pet?.OwnerId != currentUserId)
        {
            return ServiceResult<AppointmentDto>.Fail(ServiceErrorCode.Forbidden, "Başka bir üyeye ait randevuyu güncelleyemezsiniz.");
        }

        if (!isAdmin && existing.Status != AppointmentStatus.Pending)
        {
            return ServiceResult<AppointmentDto>.Fail(ServiceErrorCode.ValidationError, "Yalnızca 'Bekliyor' durumundaki randevular düzenlenebilir.");
        }

        var validation = await ValidateAndPrepareAsync(request, currentUserId, isAdmin, excludeAppointmentId: id);
        if (!validation.Success)
        {
            return ServiceResult<AppointmentDto>.Fail(validation.ErrorCode, validation.ErrorMessage!);
        }

        var (service, start, end) = validation.Data;

        existing.PetId = request.PetId;
        existing.ServiceId = request.ServiceId;
        existing.VeterinarianId = request.VeterinarianId;
        existing.StartDateTime = start;
        existing.EndDateTime = end;
        existing.DurationMinutes = service.DurationMinutes;
        existing.Fee = service.Price;

        await _context.SaveChangesAsync();

        var updated = await _context.Appointments
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(AppointmentDtoProjection)
            .FirstAsync();
        return ServiceResult<AppointmentDto>.Ok(PopulateStatusText(updated));
    }

    public async Task<ServiceResult> DeleteOrCancelAppointmentAsync(int id, string currentUserId, bool isAdmin)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment is null)
        {
            return ServiceResult.Fail(ServiceErrorCode.NotFound, "Randevu bulunamadı.");
        }

        if (!isAdmin && appointment.Pet?.OwnerId != currentUserId)
        {
            return ServiceResult.Fail(ServiceErrorCode.Forbidden, "Başka bir üyeye ait randevuyu silemez veya iptal edemezsiniz.");
        }

        if (!isAdmin && appointment.Status == AppointmentStatus.Completed)
        {
            return ServiceResult.Fail(ServiceErrorCode.ValidationError, "Tamamlanmış randevular silinemez.");
        }

        _context.Appointments.Remove(appointment);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult<AppointmentDto>> ApproveAppointmentAsync(int id, string currentUserId, bool isAdmin)
    {
        var appointment = await BuildAppointmentQuery(asNoTracking: false).FirstOrDefaultAsync(a => a.Id == id);
        if (appointment is null)
        {
            return ServiceResult<AppointmentDto>.Fail(ServiceErrorCode.NotFound, "Randevu bulunamadı.");
        }

        if (!isAdmin && appointment.Veterinarian?.UserId != currentUserId)
        {
            return ServiceResult<AppointmentDto>.Fail(ServiceErrorCode.Forbidden, "Yalnızca kendi randevularınızı onaylayabilirsiniz.");
        }

        if (appointment.Status != AppointmentStatus.Pending)
        {
            return ServiceResult<AppointmentDto>.Fail(ServiceErrorCode.ValidationError, "Yalnızca 'Bekliyor' durumundaki randevular onaylanabilir.");
        }

        appointment.Status = AppointmentStatus.Approved;
        appointment.RejectionReason = null;
        await _context.SaveChangesAsync();
        return ServiceResult<AppointmentDto>.Ok(MapToDto(appointment));
    }

    public async Task<ServiceResult<AppointmentDto>> RejectAppointmentAsync(int id, string? reason, string currentUserId, bool isAdmin)
    {
        var appointment = await BuildAppointmentQuery(asNoTracking: false).FirstOrDefaultAsync(a => a.Id == id);
        if (appointment is null)
        {
            return ServiceResult<AppointmentDto>.Fail(ServiceErrorCode.NotFound, "Randevu bulunamadı.");
        }

        if (!isAdmin && appointment.Veterinarian?.UserId != currentUserId)
        {
            return ServiceResult<AppointmentDto>.Fail(ServiceErrorCode.Forbidden, "Yalnızca kendi randevularınızı reddedebilirsiniz.");
        }

        if (appointment.Status != AppointmentStatus.Pending)
        {
            return ServiceResult<AppointmentDto>.Fail(ServiceErrorCode.ValidationError, "Yalnızca 'Bekliyor' durumundaki randevular reddedilebilir.");
        }

        appointment.Status = AppointmentStatus.Rejected;
        appointment.RejectionReason = string.IsNullOrWhiteSpace(reason) ? "Hekim tarafından uygun görülmedi." : reason.Trim();
        await _context.SaveChangesAsync();
        return ServiceResult<AppointmentDto>.Ok(MapToDto(appointment));
    }

    public async Task<ServiceResult<AppointmentDto>> CompleteAppointmentWithNoteAsync(int id, string examinationNote, string currentUserId, bool isAdmin)
    {
        var appointment = await BuildAppointmentQuery(asNoTracking: false).FirstOrDefaultAsync(a => a.Id == id);
        if (appointment is null)
        {
            return ServiceResult<AppointmentDto>.Fail(ServiceErrorCode.NotFound, "Randevu bulunamadı.");
        }

        if (!isAdmin && appointment.Veterinarian?.UserId != currentUserId)
        {
            return ServiceResult<AppointmentDto>.Fail(ServiceErrorCode.Forbidden, "Yalnızca kendi randevularınız için muayene notu girebilirsiniz.");
        }

        if (appointment.Status is AppointmentStatus.Rejected or AppointmentStatus.Cancelled)
        {
            return ServiceResult<AppointmentDto>.Fail(ServiceErrorCode.ValidationError, "Reddedilmiş veya iptal edilmiş randevu tamamlanamaz.");
        }

        if (string.IsNullOrWhiteSpace(examinationNote))
        {
            return ServiceResult<AppointmentDto>.Fail(ServiceErrorCode.ValidationError, "Muayene notu boş olamaz.");
        }

        appointment.Status = AppointmentStatus.Completed;
        appointment.ExaminationNote = examinationNote.Trim();
        await _context.SaveChangesAsync();
        return ServiceResult<AppointmentDto>.Ok(MapToDto(appointment));
    }

    private async Task<ServiceResult<(Service Service, DateTime Start, DateTime End)>> ValidateAndPrepareAsync(
        CreateAppointmentRequest request,
        string currentUserId,
        bool isAdmin,
        int? excludeAppointmentId)
    {
        var start = DateTime.SpecifyKind(
            new DateTime(request.StartDateTime.Year, request.StartDateTime.Month, request.StartDateTime.Day,
                request.StartDateTime.Hour, request.StartDateTime.Minute, 0),
            DateTimeKind.Unspecified);

        if (start <= DateTime.Now)
        {
            return ServiceResult<(Service, DateTime, DateTime)>.Fail(
                ServiceErrorCode.ValidationError,
                "Geçmiş bir tarih veya saate randevu alınamaz.");
        }

        var pet = await _context.Pets
            .AsNoTracking()
            .Where(p => p.Id == request.PetId)
            .Select(p => new { p.Id, p.OwnerId, p.Name })
            .FirstOrDefaultAsync();
        if (pet is null)
        {
            return ServiceResult<(Service, DateTime, DateTime)>.Fail(ServiceErrorCode.NotFound, "Seçilen evcil hayvan bulunamadı.");
        }

        if (!isAdmin && pet.OwnerId != currentUserId)
        {
            return ServiceResult<(Service, DateTime, DateTime)>.Fail(
                ServiceErrorCode.Forbidden,
                "Başka bir üyeye ait evcil hayvan adına randevu alamazsınız.");
        }

        var service = await _context.Services
            .AsNoTracking()
            .Include(s => s.Clinic)
                .ThenInclude(c => c!.WorkingHours)
            .FirstOrDefaultAsync(s => s.Id == request.ServiceId);

        if (service is null || !service.IsActive || service.Clinic is null || !service.Clinic.IsActive)
        {
            return ServiceResult<(Service, DateTime, DateTime)>.Fail(
                ServiceErrorCode.NotFound,
                "Seçilen hizmet bulunamadı veya aktif değil.");
        }

        var vet = await _context.Veterinarians
            .AsNoTracking()
            .AsSplitQuery()
            .Include(v => v.User)
            .Include(v => v.Services)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == request.VeterinarianId && v.IsActive);

        if (vet is null)
        {
            return ServiceResult<(Service, DateTime, DateTime)>.Fail(
                ServiceErrorCode.NotFound,
                "Seçilen veteriner hekim bulunamadı veya aktif değil.");
        }

        if (vet.ClinicId != service.ClinicId)
        {
            return ServiceResult<(Service, DateTime, DateTime)>.Fail(
                ServiceErrorCode.ValidationError,
                "Seçilen veteriner hekim bu hizmetin sunulduğu klinikte görev yapmamaktadır.");
        }

        if (!vet.Services.Any(vs => vs.ServiceId == service.Id))
        {
            return ServiceResult<(Service, DateTime, DateTime)>.Fail(
                ServiceErrorCode.ValidationError,
                $"{vet.Title} {vet.User?.FullName} seçilen '{service.Name}' hizmetini vermemektedir.");
        }

        var end = start.AddMinutes(service.DurationMinutes);
        if (end.Date != start.Date)
        {
            return ServiceResult<(Service, DateTime, DateTime)>.Fail(
                ServiceErrorCode.ValidationError,
                "Randevu süresi gün sonunu aşamaz.");
        }

        var startTime = TimeOnly.FromDateTime(start);
        var endTime = TimeOnly.FromDateTime(end);

        // 1. Klinik çalışma saatleri kontrolü
        var clinicHours = service.Clinic.WorkingHours.FirstOrDefault(w => w.DayOfWeek == start.DayOfWeek);
        if (clinicHours is null || clinicHours.IsClosed)
        {
            return ServiceResult<(Service, DateTime, DateTime)>.Fail(
                ServiceErrorCode.ValidationError,
                $"{service.Clinic.Name} {TurkishDisplayHelper.GetDayName(start.DayOfWeek)} günü kapalıdır.");
        }

        if (startTime < clinicHours.OpenTime || endTime > clinicHours.CloseTime)
        {
            return ServiceResult<(Service, DateTime, DateTime)>.Fail(
                ServiceErrorCode.ValidationError,
                $"Randevu saati ({startTime:HH:mm}-{endTime:HH:mm}), kliniğin çalışma saatleri ({clinicHours.OpenTime:HH:mm}-{clinicHours.CloseTime:HH:mm}) dışındadır.");
        }

        // 2. Hekim müsaitlik saatleri kontrolü
        var fitsVetAvailability = vet.Availabilities.Any(a =>
            a.IsAvailable
            && a.DayOfWeek == start.DayOfWeek
            && startTime >= a.StartTime
            && endTime <= a.EndTime);

        if (!fitsVetAvailability)
        {
            return ServiceResult<(Service, DateTime, DateTime)>.Fail(
                ServiceErrorCode.ValidationError,
                $"{vet.Title} {vet.User?.FullName}, {TurkishDisplayHelper.GetDayName(start.DayOfWeek)} günü {startTime:HH:mm}-{endTime:HH:mm} saatleri arasında müsait değildir.");
        }

        // 3. Hekim randevu çakışma kontrolü (hizmet süresi dahil)
        var overlappingVetAppt = await _context.Appointments
            .AsNoTracking()
            .Where(a => a.VeterinarianId == vet.Id
                        && (!excludeAppointmentId.HasValue || a.Id != excludeAppointmentId.Value)
                        && ActiveSlotStatuses.Contains(a.Status)
                        && start < a.EndDateTime
                        && end > a.StartDateTime)
            .Select(a => new { a.StartDateTime, a.EndDateTime })
            .FirstOrDefaultAsync();

        if (overlappingVetAppt is not null)
        {
            return ServiceResult<(Service, DateTime, DateTime)>.Fail(
                ServiceErrorCode.Conflict,
                $"Seçilen veteriner hekimin {overlappingVetAppt.StartDateTime:HH:mm}-{overlappingVetAppt.EndDateTime:HH:mm} saatleri arasında başka bir randevusu bulunduğu için {service.DurationMinutes} dakikalık '{service.Name}' hizmeti çakışmaktadır.");
        }

        // 4. Aynı evcil hayvanın eş zamanlı başka randevusu olamaz
        var overlappingPetAppt = await _context.Appointments
            .AsNoTracking()
            .Where(a => a.PetId == pet.Id
                        && (!excludeAppointmentId.HasValue || a.Id != excludeAppointmentId.Value)
                        && ActiveSlotStatuses.Contains(a.Status)
                        && start < a.EndDateTime
                        && end > a.StartDateTime)
            .Select(a => new { a.StartDateTime, a.EndDateTime })
            .FirstOrDefaultAsync();

        if (overlappingPetAppt is not null)
        {
            return ServiceResult<(Service, DateTime, DateTime)>.Fail(
                ServiceErrorCode.Conflict,
                $"{pet.Name} için {overlappingPetAppt.StartDateTime:HH:mm}-{overlappingPetAppt.EndDateTime:HH:mm} saatleri arasında zaten başka bir randevu bulunmaktadır.");
        }

        return ServiceResult<(Service, DateTime, DateTime)>.Ok((service, start, end));
    }

    private IQueryable<Appointment> BuildAppointmentQuery(bool asNoTracking = true)
    {
        var query = _context.Appointments
            .Include(a => a.Pet).ThenInclude(p => p!.Owner)
            .Include(a => a.Veterinarian).ThenInclude(v => v!.User)
            .Include(a => a.Veterinarian).ThenInclude(v => v!.Clinic)
            .Include(a => a.Service);

        return asNoTracking ? query.AsNoTracking() : query;
    }

    private static List<AppointmentDto> PopulateStatusText(List<AppointmentDto> items)
    {
        foreach (var item in items)
        {
            item.StatusText = TurkishDisplayHelper.GetStatusText(item.Status);
        }
        return items;
    }

    private static AppointmentDto PopulateStatusText(AppointmentDto item)
    {
        item.StatusText = TurkishDisplayHelper.GetStatusText(item.Status);
        return item;
    }

    private static AppointmentDto MapToDto(Appointment a) => new()
    {
        Id = a.Id,
        PetId = a.PetId,
        PetName = a.Pet?.Name ?? string.Empty,
        OwnerId = a.Pet?.OwnerId ?? string.Empty,
        OwnerName = a.Pet?.Owner?.FullName ?? string.Empty,
        VeterinarianId = a.VeterinarianId,
        VeterinarianName = a.Veterinarian is null ? string.Empty : $"{a.Veterinarian.Title} {a.Veterinarian.User?.FullName}".Trim(),
        ClinicId = a.Veterinarian?.ClinicId ?? 0,
        ClinicName = a.Veterinarian?.Clinic?.Name ?? string.Empty,
        ServiceId = a.ServiceId,
        ServiceName = a.Service?.Name ?? string.Empty,
        StartDateTime = a.StartDateTime,
        EndDateTime = a.EndDateTime,
        DurationMinutes = a.DurationMinutes,
        Fee = a.Fee,
        Status = a.Status,
        StatusText = TurkishDisplayHelper.GetStatusText(a.Status),
        RejectionReason = a.RejectionReason,
        ExaminationNote = a.ExaminationNote,
        CreatedAt = a.CreatedAt
    };
}

using System.ComponentModel;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Server;
using VeterinerKlinik.Web.Models.Dtos;
using VeterinerKlinik.Web.Security;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Mcp;

[McpServerToolType]
[Authorize(AuthenticationSchemes = McpBearerAuthenticationHandler.SchemeName)]
public sealed class VeterinerMcpTools
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly IHttpContextAccessor _httpContextAccessor;

    public VeterinerMcpTools(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    [McpServerTool(Name = "hizmetleri_listele")]
    [Description("Kliniklerde sunulan aktif veteriner hizmetlerini, sürelerini (dakika) ve ücretlerini listeler.")]
    public async Task<string> HizmetleriListeleAsync()
    {
        var (context, _, _) = RequireAuthenticatedContext();
        var catalogService = context.RequestServices.GetRequiredService<IServiceCatalogService>();
        var services = await catalogService.GetServicesAsync(onlyActive: true);
        return JsonSerializer.Serialize(services, JsonOptions);
    }

    [McpServerTool(Name = "hayvanlarimi_listele")]
    [Description("Oturum açmış hayvan sahibine ait kayıtlı evcil hayvanları listeler.")]
    public async Task<string> HayvanlarimiListeleAsync()
    {
        var (context, userId, _) = RequireAuthenticatedContext();
        var petService = context.RequestServices.GetRequiredService<IPetService>();
        var pets = await petService.GetPetsForUserAsync(userId);
        return JsonSerializer.Serialize(pets, JsonOptions);
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Belirli bir tarih (YYYY-AA-GG) ve hizmet ID için o gün boş olan veteriner hekimleri ve uygun randevu saatlerini listeler.")]
    public async Task<string> UygunSaatlerAsync(
        [Description("Hizmet ID değeri (hizmetleri_listele aracından alınabilir)")] int hizmetId,
        [Description("Randevu tarihi, YYYY-MM-DD biçiminde (örneğin 2026-12-21)")] string tarih)
    {
        var (context, _, _) = RequireAuthenticatedContext();
        if (!DateOnly.TryParseExact(tarih.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                mesaj = "Tarih biçimi geçersiz. Lütfen YYYY-MM-DD formatında girin (ör. 2026-12-21)."
            }, JsonOptions);
        }

        var appointmentService = context.RequestServices.GetRequiredService<IAppointmentService>();
        var result = await appointmentService.GetAvailableSlotsAsync(hizmetId, parsedDate);
        if (!result.Success)
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                mesaj = result.ErrorMessage
            }, JsonOptions);
        }

        if (result.Data!.Count == 0)
        {
            return JsonSerializer.Serialize(new
            {
                basarili = true,
                mesaj = $"{tarih} tarihinde bu hizmet için uygun boş saat bulunmamaktadır.",
                hekimler = Array.Empty<object>()
            }, JsonOptions);
        }

        return JsonSerializer.Serialize(new
        {
            basarili = true,
            tarih,
            hekimler = result.Data
        }, JsonOptions);
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Yalnızca kimliği doğrulanmış kullanıcının belirttiği addaki evcil hayvanının geçmiş ve yaklaşan aşılarını döner.")]
    public async Task<string> AsiTakvimiAsync(
        [Description("Evcil hayvanın adı (örneğin Pamuk)")] string hayvanAdi)
    {
        var (context, userId, _) = RequireAuthenticatedContext();
        var vaccinationService = context.RequestServices.GetRequiredService<IVaccinationService>();
        var result = await vaccinationService.GetPetVaccinationSummaryByNameAsync(hayvanAdi, userId);

        if (!result.Success)
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                mesaj = result.ErrorMessage
            }, JsonOptions);
        }

        return JsonSerializer.Serialize(new
        {
            basarili = true,
            hayvan = result.Data
        }, JsonOptions);
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Kullanıcının evcil hayvanı için 'Bekliyor' durumunda randevu oluşturur; hekim müsait değilse veya hizmet süresi nedeniyle çakışma varsa nedenini açıklar.")]
    public async Task<string> RandevuOlusturAsync(
        [Description("Kullanıcıya ait evcil hayvanın adı (örneğin Pamuk)")] string hayvanAdi,
        [Description("Alınacak hizmetin ID değeri")] int hizmetId,
        [Description("Veteriner hekim ID değeri")] int veterinerId,
        [Description("Randevu başlangıç tarih ve saati (örneğin 2026-12-21 10:30 veya 2026-12-21T10:30)")] string tarihSaat)
    {
        var (context, userId, isAdmin) = RequireAuthenticatedContext();

        if (!DateTime.TryParseExact(
                tarihSaat.Trim(),
                ["yyyy-MM-dd HH:mm", "yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-dd HH:mm:ss"],
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsedDateTime))
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                mesaj = "Tarih/saat biçimi geçersiz. Lütfen 'YYYY-MM-DD HH:mm' formatında girin (ör. 2026-12-21 10:30)."
            }, JsonOptions);
        }

        var petService = context.RequestServices.GetRequiredService<IPetService>();
        var userPets = await petService.GetPetsForUserAsync(userId);
        var normalizedPetName = hayvanAdi.Trim();
        var matchedPet = userPets.FirstOrDefault(p => p.Name.Equals(normalizedPetName, StringComparison.OrdinalIgnoreCase));

        if (matchedPet is null)
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                mesaj = $"Hesabınızda '{normalizedPetName}' adında bir evcil hayvan bulunamadı."
            }, JsonOptions);
        }

        var appointmentService = context.RequestServices.GetRequiredService<IAppointmentService>();
        var result = await appointmentService.CreateAppointmentAsync(
            new CreateAppointmentRequest
            {
                PetId = matchedPet.Id,
                ServiceId = hizmetId,
                VeterinarianId = veterinerId,
                StartDateTime = parsedDateTime
            },
            userId,
            isAdmin);

        if (!result.Success)
        {
            return JsonSerializer.Serialize(new
            {
                basarili = false,
                mesaj = result.ErrorMessage
            }, JsonOptions);
        }

        return JsonSerializer.Serialize(new
        {
            basarili = true,
            mesaj = "Randevu 'Bekliyor' durumunda oluşturuldu.",
            randevu = result.Data
        }, JsonOptions);
    }

    private (HttpContext Context, string UserId, bool IsAdmin) RequireAuthenticatedContext()
    {
        var context = _httpContextAccessor.HttpContext
            ?? throw new InvalidOperationException("HTTP bağlamı bulunamadı.");

        if (context.User.Identity?.IsAuthenticated != true)
        {
            throw new UnauthorizedAccessException("Bu MCP aracını çağırmak için geçerli bir Bearer erişim anahtarı gereklidir.");
        }

        var userId = context.User.GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            throw new UnauthorizedAccessException("Kullanıcı kimliği doğrulanamadı.");
        }

        return (context, userId, context.User.IsAdmin());
    }
}

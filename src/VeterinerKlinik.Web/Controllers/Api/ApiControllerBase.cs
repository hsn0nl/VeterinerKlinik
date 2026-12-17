using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Services.Common;

namespace VeterinerKlinik.Web.Controllers.Api;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected IActionResult FromServiceError(ServiceResult result)
    {
        var payload = new { error = result.ErrorMessage ?? "İşlem sırasında bir hata oluştu." };
        return result.ErrorCode switch
        {
            ServiceErrorCode.NotFound => NotFound(payload),
            ServiceErrorCode.Forbidden => StatusCode(StatusCodes.Status403Forbidden, payload),
            ServiceErrorCode.Conflict => Conflict(payload),
            ServiceErrorCode.ValidationError => BadRequest(payload),
            _ => BadRequest(payload)
        };
    }
}

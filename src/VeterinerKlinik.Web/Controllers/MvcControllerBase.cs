using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Services.Common;

namespace VeterinerKlinik.Web.Controllers;

public abstract class MvcControllerBase : Controller
{
    protected IActionResult HandleServiceFailure(ServiceResult result)
    {
        return result.ErrorCode switch
        {
            ServiceErrorCode.Forbidden => Forbid(),
            ServiceErrorCode.NotFound => NotFound(),
            _ => BadRequest(result.ErrorMessage)
        };
    }

    protected void SetTempSuccess(string message) => TempData["SuccessMessage"] = message;
    protected void SetTempError(string message) => TempData["ErrorMessage"] = message;
}

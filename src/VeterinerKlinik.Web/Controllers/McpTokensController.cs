using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Security;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Controllers;

[Authorize]
public class McpTokensController : MvcControllerBase
{
    private readonly IMcpTokenService _tokenService;

    public McpTokensController(IMcpTokenService tokenService)
    {
        _tokenService = tokenService;
    }

    public async Task<IActionResult> Index()
    {
        var tokens = await _tokenService.GetUserTokensAsync(User.GetUserId());
        return View(tokens);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string name)
    {
        var result = await _tokenService.CreateTokenAsync(User.GetUserId(), name);
        if (!result.Success)
        {
            SetTempError(result.ErrorMessage ?? "Anahtar oluşturulamadı.");
            return RedirectToAction(nameof(Index));
        }

        TempData["NewMcpToken"] = result.Data!.PlainTextToken;
        SetTempSuccess($"'{result.Data.Name}' adlı MCP erişim anahtarı oluşturuldu. Güvenlik gereği yalnızca bir kez görüntülenir.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke(int id)
    {
        var result = await _tokenService.RevokeTokenAsync(id, User.GetUserId());
        if (!result.Success)
        {
            return HandleServiceFailure(result);
        }

        SetTempSuccess("MCP erişim anahtarı iptal edildi.");
        return RedirectToAction(nameof(Index));
    }
}

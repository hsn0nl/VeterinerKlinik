using System.Security.Claims;
using VeterinerKlinik.Web.Models.Dtos;
using VeterinerKlinik.Web.Services.Common;

namespace VeterinerKlinik.Web.Services.Interfaces;

public interface IMcpTokenService
{
    Task<List<McpTokenDto>> GetUserTokensAsync(string userId);
    Task<ServiceResult<CreatedMcpTokenDto>> CreateTokenAsync(string userId, string name);
    Task<ServiceResult> RevokeTokenAsync(int tokenId, string userId);
    Task<ClaimsPrincipal?> ValidateTokenAsync(string rawToken, string authenticationScheme);
}

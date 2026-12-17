using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Dtos;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Services.Common;
using VeterinerKlinik.Web.Services.Interfaces;

namespace VeterinerKlinik.Web.Services.Implementations;

public class McpTokenService : IMcpTokenService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public McpTokenService(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<List<McpTokenDto>> GetUserTokensAsync(string userId)
    {
        return await _context.McpApiTokens
            .AsNoTracking()
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new McpTokenDto
            {
                Id = t.Id,
                Name = t.Name,
                CreatedAt = t.CreatedAt,
                ExpiresAt = t.ExpiresAt,
                IsRevoked = t.IsRevoked
            })
            .ToListAsync();
    }

    public async Task<ServiceResult<CreatedMcpTokenDto>> CreateTokenAsync(string userId, string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return ServiceResult<CreatedMcpTokenDto>.Fail(ServiceErrorCode.ValidationError, "Anahtar adı zorunludur.");
        }

        var randomBytes = RandomNumberGenerator.GetBytes(32);
        var plainTextToken = "vk_" + Convert.ToBase64String(randomBytes)
            .Replace("+", "-")
            .Replace("/", "_")
            .TrimEnd('=');

        var hash = ComputeSha256Hex(plainTextToken);

        var entity = new McpApiToken
        {
            UserId = userId,
            Name = name.Trim(),
            TokenHash = hash,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMonths(6),
            IsRevoked = false
        };

        _context.McpApiTokens.Add(entity);
        await _context.SaveChangesAsync();

        return ServiceResult<CreatedMcpTokenDto>.Ok(new CreatedMcpTokenDto
        {
            Id = entity.Id,
            Name = entity.Name,
            PlainTextToken = plainTextToken,
            CreatedAt = entity.CreatedAt
        });
    }

    public async Task<ServiceResult> RevokeTokenAsync(int tokenId, string userId)
    {
        var token = await _context.McpApiTokens.FirstOrDefaultAsync(t => t.Id == tokenId);
        if (token is null)
        {
            return ServiceResult.Fail(ServiceErrorCode.NotFound, "Erişim anahtarı bulunamadı.");
        }

        if (token.UserId != userId)
        {
            return ServiceResult.Fail(ServiceErrorCode.Forbidden, "Başka bir kullanıcıya ait erişim anahtarını iptal edemezsiniz.");
        }

        token.IsRevoked = true;
        await _context.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ClaimsPrincipal?> ValidateTokenAsync(string rawToken, string authenticationScheme)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
        {
            return null;
        }

        var hash = ComputeSha256Hex(rawToken.Trim());
        var now = DateTime.UtcNow;

        var tokenRecord = await _context.McpApiTokens
            .AsNoTracking()
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash
                                      && !t.IsRevoked
                                      && (!t.ExpiresAt.HasValue || t.ExpiresAt.Value > now));

        if (tokenRecord?.User is null)
        {
            return null;
        }

        var roles = await _userManager.GetRolesAsync(tokenRecord.User);
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, tokenRecord.User.Id),
            new(ClaimTypes.Name, tokenRecord.User.UserName ?? tokenRecord.User.Email ?? tokenRecord.User.Id),
            new(ClaimTypes.Email, tokenRecord.User.Email ?? string.Empty),
            new("FullName", tokenRecord.User.FullName)
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var identity = new ClaimsIdentity(claims, authenticationScheme);
        return new ClaimsPrincipal(identity);
    }

    private static string ComputeSha256Hex(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}

using PluralHealth.Api.Models;

namespace PluralHealth.Api.Security;

public interface IAuthContextAccessor
{
    Result<AuthContext> GetContext();
}

public sealed class AuthContextAccessor : IAuthContextAccessor
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AuthContextAccessor(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Result<AuthContext> GetContext()
    {
        var context = _httpContextAccessor.HttpContext;
        if (context is null)
        {
            return Result<AuthContext>.Fail("No HTTP context is available.");
        }

        var user = context.User;
        if (user?.Identity is null || !user.Identity.IsAuthenticated)
        {
            return Result<AuthContext>.Fail("User is not authenticated.");
        }

        var userIdValue = user.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var role = user.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
        var facilityValue = user.FindFirst(AuthConstants.FacilityClaimType)?.Value;

        if (string.IsNullOrWhiteSpace(userIdValue) || !Guid.TryParse(userIdValue, out var userId))
        {
            return Result<AuthContext>.Fail("User was not resolved for this request.");
        }

        if (string.IsNullOrWhiteSpace(role))
        {
            return Result<AuthContext>.Fail("Role was not resolved for this request.");
        }

        if (string.IsNullOrWhiteSpace(facilityValue) || !Guid.TryParse(facilityValue, out var facilityId))
        {
            return Result<AuthContext>.Fail("Facility was not resolved for this request.");
        }

        return Result<AuthContext>.Ok(new AuthContext(userId, facilityId, role));
    }
}


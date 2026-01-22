using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using PluralHealth.Api.Models;
using PluralHealth.Api.Security;

namespace PluralHealth.Api.Services;

public sealed class JwtTokenService
{
    private readonly JwtOptions _options;

    public JwtTokenService(IOptions<JwtOptions> options)
    {
        _options = options.Value;
    }

    public Result<AuthResponse> CreateToken(UserAccount user, string facilityId, string role)
    {
        var normalizedFacilityId = InMemoryDataStore.NormalizeFacilityId(facilityId);
        if (!normalizedFacilityId.Success || string.IsNullOrWhiteSpace(normalizedFacilityId.Value))
        {
            return Result<AuthResponse>.Fail(normalizedFacilityId.Error ?? "Facility is invalid.");
        }

        var facilityValue = normalizedFacilityId.Value;
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, role),
            new(AuthConstants.FacilityClaimType, facilityValue)
        };

        var expires = DateTime.UtcNow.AddMinutes(_options.TokenMinutes);
        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            expires: expires,
            signingCredentials: creds);

        return Result<AuthResponse>.Ok(new AuthResponse
        {
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            UserId = user.Id,
            FacilityId = facilityValue,
            Role = role,
            ExpiresAtUtc = expires
        });
    }
}

public sealed class JwtOptions
{
    public string Issuer { get; init; } = string.Empty;
    public string Audience { get; init; } = string.Empty;
    public string SigningKey { get; init; } = string.Empty;
    public int TokenMinutes { get; init; } = 60;
}


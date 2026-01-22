using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PluralHealth.Api.Models;
using PluralHealth.Api.Security;
using PluralHealth.Api.Services;

namespace PluralHealth.Api.Controllers;

[Route("api/auth")]
public sealed class AuthController : ApiControllerBase
{
    private readonly AuthService _authService;

    public AuthController(IAuthContextAccessor authContextAccessor, AuthService authService)
        : base(authContextAccessor)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    [Authorize(Roles = AuthConstants.AdminRole)]
    public ActionResult<AuthResponse> Register([FromBody] RegisterRequest request)
    {
        return ToActionResult(_authService.Register(request));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public ActionResult<AuthResponse> Login([FromBody] LoginRequest request)
    {
        return ToActionResult(_authService.Login(request));
    }

    [HttpPost("roles/assign")]
    [Authorize(Roles = AuthConstants.AdminRole)]
    public ActionResult<AuthResponse> AssignRole([FromBody] AssignRoleRequest request)
    {
        return ToActionResult(_authService.AssignRole(request));
    }

    [HttpGet("users")]
    [Authorize(Roles = AuthConstants.AdminRole)]
    public ActionResult<PagedResponse<UserDto>> GetUsers([FromQuery] int? page, [FromQuery] int? pageSize)
    {
        var authResult = GetAuthContext();
        if (!authResult.Success || authResult.Value is null)
        {
            return Unauthorized(new { message = authResult.Error ?? "Unauthorized." });
        }

        return ToActionResult(_authService.GetUsers(authResult.Value.FacilityId, page, pageSize));
    }

    [HttpGet("users/{userId:guid}")]
    [Authorize(Roles = AuthConstants.AdminRole)]
    public ActionResult<UserDto> GetUser(Guid userId)
    {
        var authResult = GetAuthContext();
        if (!authResult.Success || authResult.Value is null)
        {
            return Unauthorized(new { message = authResult.Error ?? "Unauthorized." });
        }

        return ToActionResult(_authService.GetUser(authResult.Value.FacilityId, userId));
    }

    [HttpGet("roles")]
    [Authorize(Roles = AuthConstants.AdminRole)]
    public ActionResult<PagedResponse<RoleAssignmentDto>> GetRoles([FromQuery] int? page, [FromQuery] int? pageSize)
    {
        var authResult = GetAuthContext();
        if (!authResult.Success || authResult.Value is null)
        {
            return Unauthorized(new { message = authResult.Error ?? "Unauthorized." });
        }

        return ToActionResult(_authService.GetRoleAssignments(authResult.Value.FacilityId, page, pageSize));
    }

    [HttpGet("roles/{userId:guid}")]
    [Authorize(Roles = AuthConstants.AdminRole)]
    public ActionResult<IReadOnlyList<RoleAssignmentDto>> GetRolesForUser(Guid userId)
    {
        var authResult = GetAuthContext();
        if (!authResult.Success || authResult.Value is null)
        {
            return Unauthorized(new { message = authResult.Error ?? "Unauthorized." });
        }

        return ToActionResult(_authService.GetRoleAssignments(authResult.Value.FacilityId, userId));
    }
}


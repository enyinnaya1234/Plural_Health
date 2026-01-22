using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PluralHealth.Api.Models;
using PluralHealth.Api.Security;

namespace PluralHealth.Api.Controllers;

[ApiController]
[Authorize]
public abstract class ApiControllerBase : ControllerBase
{
    private readonly IAuthContextAccessor _authContextAccessor;

    protected ApiControllerBase(IAuthContextAccessor authContextAccessor)
    {
        _authContextAccessor = authContextAccessor;
    }

    protected Result<AuthContext> GetAuthContext() => _authContextAccessor.GetContext();

    protected ActionResult? EnsureRole(AuthContext context, string role)
    {
        if (!string.Equals(context.Role, role, StringComparison.OrdinalIgnoreCase))
        {
            return Forbid();
        }

        return null;
    }

    protected ActionResult<T> ToActionResult<T>(Result<T> result)
    {
        if (result.Success && result.Value is not null)
        {
            return Ok(result.Value);
        }

        return BadRequest(new { message = result.Error ?? "Request failed." });
    }

    protected ActionResult ToActionResult(Result result)
    {
        return result.Success
            ? Ok()
            : BadRequest(new { message = result.Error ?? "Request failed." });
    }
}


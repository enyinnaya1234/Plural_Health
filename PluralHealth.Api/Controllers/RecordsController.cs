using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PluralHealth.Api.Models;
using PluralHealth.Api.Security;
using PluralHealth.Api.Services;

namespace PluralHealth.Api.Controllers;

[Route("api/records")]
[Authorize(Roles = $"{AuthConstants.FrontDeskRole},{AuthConstants.AdminRole}")]
public sealed class RecordsController : ApiControllerBase
{
    private readonly RecordsService _recordsService;

    public RecordsController(IAuthContextAccessor authContextAccessor, RecordsService recordsService)
        : base(authContextAccessor)
    {
        _recordsService = recordsService;
    }

    [HttpGet]
    public ActionResult<PagedResponse<RecordDto>> GetRecords(
        [FromQuery] DateTime? start,
        [FromQuery] DateTime? end,
        [FromQuery] Guid? clinicId,
        [FromQuery] string? search,
        [FromQuery] string? sort,
        [FromQuery] int? page,
        [FromQuery] int? pageSize)
    {
        var authResult = GetAuthContext();
        if (!authResult.Success || authResult.Value is null)
        {
            return Unauthorized(new { message = authResult.Error ?? "Unauthorized." });
        }

        var response = _recordsService.GetRecords(
            authResult.Value.FacilityId,
            start,
            end,
            clinicId,
            search,
            sort,
            page,
            pageSize);

        return ToActionResult(response);
    }
}


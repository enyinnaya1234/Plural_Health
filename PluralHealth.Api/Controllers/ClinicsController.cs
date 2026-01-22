using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PluralHealth.Api.Models;
using PluralHealth.Api.Security;
using PluralHealth.Api.Services;

namespace PluralHealth.Api.Controllers;

[Route("api/clinics")]
[Authorize(Roles = $"{AuthConstants.FrontDeskRole},{AuthConstants.AdminRole}")]
public sealed class ClinicsController : ApiControllerBase
{
    private readonly ClinicsService _clinicsService;

    public ClinicsController(IAuthContextAccessor authContextAccessor, ClinicsService clinicsService)
        : base(authContextAccessor)
    {
        _clinicsService = clinicsService;
    }

    [HttpGet]
    public ActionResult<PagedResponse<ClinicDto>> GetClinics([FromQuery] int? page, [FromQuery] int? pageSize)
    {
        var authResult = GetAuthContext();
        if (!authResult.Success || authResult.Value is null)
        {
            return Unauthorized(new { message = authResult.Error ?? "Unauthorized." });
        }

        return ToActionResult(_clinicsService.GetClinics(authResult.Value.FacilityId, page, pageSize));
    }

    [HttpGet("{clinicId:guid}")]
    public ActionResult<ClinicDto> GetClinic(Guid clinicId)
    {
        var authResult = GetAuthContext();
        if (!authResult.Success || authResult.Value is null)
        {
            return Unauthorized(new { message = authResult.Error ?? "Unauthorized." });
        }

        return ToActionResult(_clinicsService.GetClinic(authResult.Value.FacilityId, clinicId));
    }
}


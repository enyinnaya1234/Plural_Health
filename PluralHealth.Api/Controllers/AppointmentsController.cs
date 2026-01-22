using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PluralHealth.Api.Models;
using PluralHealth.Api.Security;
using PluralHealth.Api.Services;

namespace PluralHealth.Api.Controllers;

[Route("api/appointments")]
[Authorize(Roles = $"{AuthConstants.FrontDeskRole},{AuthConstants.AdminRole}")]
public sealed class AppointmentsController : ApiControllerBase
{
    private readonly AppointmentsService _appointmentsService;

    public AppointmentsController(IAuthContextAccessor authContextAccessor, AppointmentsService appointmentsService)
        : base(authContextAccessor)
    {
        _appointmentsService = appointmentsService;
    }

    [HttpPost]
    public ActionResult<AppointmentResponse> CreateAppointment([FromBody] CreateAppointmentRequest request)
    {
        var authResult = GetAuthContext();
        if (!authResult.Success || authResult.Value is null)
        {
            return Unauthorized(new { message = authResult.Error ?? "Unauthorized." });
        }

        var response = _appointmentsService.CreateAppointment(authResult.Value.FacilityId, request);
        if (!response.Success || response.Value is null)
        {
            return BadRequest(new { message = response.Error ?? "Unable to create appointment." });
        }

        return Created($"/api/appointments/{response.Value.AppointmentId}", response.Value);
    }

    [HttpGet]
    public ActionResult<PagedResponse<AppointmentResponse>> GetAppointments([FromQuery] int? page, [FromQuery] int? pageSize)
    {
        var authResult = GetAuthContext();
        if (!authResult.Success || authResult.Value is null)
        {
            return Unauthorized(new { message = authResult.Error ?? "Unauthorized." });
        }

        return ToActionResult(_appointmentsService.GetAppointments(authResult.Value.FacilityId, page, pageSize));
    }

    [HttpGet("{appointmentId:guid}")]
    public ActionResult<AppointmentResponse> GetAppointment(Guid appointmentId)
    {
        var authResult = GetAuthContext();
        if (!authResult.Success || authResult.Value is null)
        {
            return Unauthorized(new { message = authResult.Error ?? "Unauthorized." });
        }

        return ToActionResult(_appointmentsService.GetAppointment(authResult.Value.FacilityId, appointmentId));
    }
}


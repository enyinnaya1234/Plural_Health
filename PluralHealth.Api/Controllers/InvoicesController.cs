using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PluralHealth.Api.Models;
using PluralHealth.Api.Security;
using PluralHealth.Api.Services;

namespace PluralHealth.Api.Controllers;

[Route("api/invoices")]
[Authorize(Roles = $"{AuthConstants.FrontDeskRole},{AuthConstants.AdminRole}")]
public sealed class InvoicesController : ApiControllerBase
{
    private readonly InvoicesService _invoicesService;

    public InvoicesController(IAuthContextAccessor authContextAccessor, InvoicesService invoicesService)
        : base(authContextAccessor)
    {
        _invoicesService = invoicesService;
    }

    [HttpPost]
    public ActionResult<InvoiceResponse> CreateInvoice([FromBody] CreateInvoiceRequest request)
    {
        var authResult = GetAuthContext();
        if (!authResult.Success || authResult.Value is null)
        {
            return Unauthorized(new { message = authResult.Error ?? "Unauthorized." });
        }

        var response = _invoicesService.CreateInvoice(authResult.Value.FacilityId, request);
        return ToActionResult(response);
    }

    [HttpGet]
    public ActionResult<PagedResponse<InvoiceResponse>> GetInvoices([FromQuery] int? page, [FromQuery] int? pageSize)
    {
        var authResult = GetAuthContext();
        if (!authResult.Success || authResult.Value is null)
        {
            return Unauthorized(new { message = authResult.Error ?? "Unauthorized." });
        }

        return ToActionResult(_invoicesService.GetInvoices(authResult.Value.FacilityId, page, pageSize));
    }

    [HttpGet("{invoiceId:guid}")]
    public ActionResult<InvoiceResponse> GetInvoice(Guid invoiceId)
    {
        var authResult = GetAuthContext();
        if (!authResult.Success || authResult.Value is null)
        {
            return Unauthorized(new { message = authResult.Error ?? "Unauthorized." });
        }

        var response = _invoicesService.GetInvoice(authResult.Value.FacilityId, invoiceId);
        return ToActionResult(response);
    }

    [HttpPost("{invoiceId:guid}/pay")]
    public ActionResult<PaymentResponse> PayInvoice(Guid invoiceId, [FromBody] PayInvoiceRequest request)
    {
        var authResult = GetAuthContext();
        if (!authResult.Success || authResult.Value is null)
        {
            return Unauthorized(new { message = authResult.Error ?? "Unauthorized." });
        }

        var response = _invoicesService.PayInvoice(authResult.Value.FacilityId, invoiceId, request);
        return ToActionResult(response);
    }
}


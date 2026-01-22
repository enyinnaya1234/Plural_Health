using PluralHealth.Api.Models;

namespace PluralHealth.Api.Services;

public sealed class InvoicesService
{
    private readonly InMemoryDataStore _store;
    private readonly ILogger<InvoicesService> _logger;
    private const int DefaultPageSize = 20;

    public InvoicesService(InMemoryDataStore store, ILogger<InvoicesService> logger)
    {
        _store = store;
        _logger = logger;
    }

    public Result<InvoiceResponse> CreateInvoice(Guid facilityId, CreateInvoiceRequest request)
    {
        if (request.AppointmentId == Guid.Empty)
        {
            return Result<InvoiceResponse>.Fail("Appointment is required to create an invoice.");
        }

        var invoiceResult = _store.CreateInvoice(facilityId, request);
        if (!invoiceResult.Success || invoiceResult.Value is null)
        {
            return Result<InvoiceResponse>.Fail(invoiceResult.Error ?? "Unable to create invoice.");
        }

        var invoice = invoiceResult.Value;
        _logger.LogInformation("Invoice created for appointment {AppointmentId}", invoice.AppointmentId);

        var patient = _store.Patients.FirstOrDefault(p => p.Id == invoice.PatientId);
        return Result<InvoiceResponse>.Ok(MapInvoice(invoice, patient));
    }

    public Result<PaymentResponse> PayInvoice(Guid facilityId, Guid invoiceId, PayInvoiceRequest request)
    {
        var paymentResult = _store.PayInvoice(facilityId, invoiceId, request.Amount);
        if (!paymentResult.Success || paymentResult.Value is null)
        {
            return Result<PaymentResponse>.Fail(paymentResult.Error ?? "Unable to pay invoice.");
        }

        var invoice = paymentResult.Value.Invoice;
        var payment = paymentResult.Value.Payment;
        var patient = paymentResult.Value.Patient;
        _logger.LogInformation("Invoice {InvoiceId} paid via wallet", invoice.Id);

        return Result<PaymentResponse>.Ok(new PaymentResponse
        {
            PaymentId = payment.Id,
            InvoiceId = invoice.Id,
            Amount = payment.Amount,
            Currency = invoice.Currency,
            WalletBalance = patient.Wallet.Balance,
            WalletCurrency = patient.Wallet.Currency,
            Status = invoice.Status
        });
    }

    public Result<PagedResponse<InvoiceResponse>> GetInvoices(Guid facilityId, int? page, int? pageSize)
    {
        try
        {
            _logger.LogInformation("Invoices list loaded for facility {FacilityId}", facilityId);

            var invoices = _store.GetInvoices(facilityId)
                .Select(invoice => MapInvoice(invoice, _store.Patients.FirstOrDefault(p => p.Id == invoice.PatientId)))
                .ToList();

            var resolvedPage = Math.Max(1, page.GetValueOrDefault(1));
            var resolvedPageSize = Math.Max(1, pageSize.GetValueOrDefault(DefaultPageSize));
            var total = invoices.Count;
            var items = invoices
                .Skip((resolvedPage - 1) * resolvedPageSize)
                .Take(resolvedPageSize)
                .ToList();

            return Result<PagedResponse<InvoiceResponse>>.Ok(new PagedResponse<InvoiceResponse>
            {
                Page = resolvedPage,
                PageSize = resolvedPageSize,
                TotalCount = total,
                Items = items,
                Message = items.Count == 0 ? "No invoices found." : null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading invoices for facility {FacilityId}", facilityId);
            return Result<PagedResponse<InvoiceResponse>>.Fail("Unable to load invoices. Please try again.");
        }
    }

    public Result<InvoiceResponse> GetInvoice(Guid facilityId, Guid invoiceId)
    {
        var invoiceResult = _store.GetInvoice(facilityId, invoiceId);
        if (!invoiceResult.Success || invoiceResult.Value is null)
        {
            return Result<InvoiceResponse>.Fail(invoiceResult.Error ?? "Invoice not found.");
        }

        var patient = _store.Patients.FirstOrDefault(p => p.Id == invoiceResult.Value.PatientId);
        return Result<InvoiceResponse>.Ok(MapInvoice(invoiceResult.Value, patient));
    }

    private static InvoiceResponse MapInvoice(Invoice invoice, Patient? patient)
    {
        return new InvoiceResponse
        {
            InvoiceId = invoice.Id,
            AppointmentId = invoice.AppointmentId,
            Status = invoice.Status,
            Subtotal = invoice.Subtotal,
            DiscountAmount = invoice.DiscountAmount,
            Total = invoice.Total,
            Currency = invoice.Currency,
            Items = invoice.Items.Select(item => new InvoiceItemResponse
            {
                Description = item.Description,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                LineTotal = item.LineTotal
            }).ToList(),
            WalletBalance = patient?.Wallet.Balance ?? 0m,
            WalletCurrency = patient?.Wallet.Currency ?? string.Empty
        };
    }
}


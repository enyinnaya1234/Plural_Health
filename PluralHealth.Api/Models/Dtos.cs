namespace PluralHealth.Api.Models;

public sealed class RecordDto
{
    public Guid AppointmentId { get; init; }
    public string PatientName { get; init; } = string.Empty;
    public string PatientCode { get; init; } = string.Empty;
    public string PatientPhone { get; init; } = string.Empty;
    public DateTime AppointmentTime { get; init; }
    public string Status { get; init; } = string.Empty;
    public string Clinic { get; init; } = string.Empty;
    public decimal WalletBalance { get; init; }
    public string WalletCurrency { get; init; } = string.Empty;
}

public sealed class PagedResponse<T>
{
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
    public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();
    public string? Message { get; init; }
    public DateTime? Start { get; init; }
    public DateTime? End { get; init; }
    public Guid? ClinicId { get; init; }
    public string? Search { get; init; }
    public string? Sort { get; init; }
}

public sealed class CreateAppointmentRequest
{
    public string PatientName { get; init; } = string.Empty;
    public string PatientPhone { get; init; } = string.Empty;
    public string? PatientCode { get; init; }
    public Guid ClinicId { get; init; }
    public DateTime StartTime { get; init; }
    public string AppointmentType { get; init; } = string.Empty;
}

public sealed class AppointmentResponse
{
    public Guid AppointmentId { get; init; }
    public string PatientName { get; init; } = string.Empty;
    public string PatientCode { get; init; } = string.Empty;
    public DateTime StartTime { get; init; }
    public string Status { get; init; } = string.Empty;
    public string Clinic { get; init; } = string.Empty;
    public decimal WalletBalance { get; init; }
    public string WalletCurrency { get; init; } = string.Empty;
}

public sealed class CreateInvoiceItemRequest
{
    public string Description { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public decimal UnitPrice { get; init; }
}

public sealed class InvoiceItemResponse
{
    public string Description { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal LineTotal { get; init; }
}

public sealed class CreateInvoiceRequest
{
    public Guid AppointmentId { get; init; }
    public decimal? DiscountPercent { get; init; }
    public List<CreateInvoiceItemRequest> Items { get; init; } = new();
}

public sealed class InvoiceResponse
{
    public Guid InvoiceId { get; init; }
    public Guid AppointmentId { get; init; }
    public string Status { get; init; } = string.Empty;
    public decimal Subtotal { get; init; }
    public decimal DiscountAmount { get; init; }
    public decimal Total { get; init; }
    public string Currency { get; init; } = string.Empty;
    public IReadOnlyList<InvoiceItemResponse> Items { get; init; } = Array.Empty<InvoiceItemResponse>();
    public decimal WalletBalance { get; init; }
    public string WalletCurrency { get; init; } = string.Empty;
}

public sealed class PayInvoiceRequest
{
    public decimal? Amount { get; init; }
}

public sealed class PaymentResponse
{
    public Guid PaymentId { get; init; }
    public Guid InvoiceId { get; init; }
    public decimal Amount { get; init; }
    public string Currency { get; init; } = string.Empty;
    public decimal WalletBalance { get; init; }
    public string WalletCurrency { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
}

public sealed class ClinicDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
}

public sealed class RegisterRequest
{
    public string Email { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string FacilityId { get; init; } = string.Empty;
    public string? Role { get; init; }
}

public sealed class LoginRequest
{
    public string Email { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public string FacilityId { get; init; } = string.Empty;
}

public sealed class AuthResponse
{
    public string Token { get; init; } = string.Empty;
    public Guid UserId { get; init; }
    public string FacilityId { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
    public DateTime ExpiresAtUtc { get; init; }
}

public sealed class UserDto
{
    public Guid UserId { get; init; }
    public string Email { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
}

public sealed class RoleAssignmentDto
{
    public Guid UserId { get; init; }
    public string Email { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
    public string FacilityId { get; init; } = string.Empty;
}

public sealed class AssignRoleRequest
{
    public string Email { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
    public string FacilityId { get; init; } = string.Empty;
}


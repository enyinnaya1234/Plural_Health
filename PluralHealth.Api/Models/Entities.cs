namespace PluralHealth.Api.Models;

public sealed class Clinic
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public Guid FacilityId { get; init; }
}

public sealed class Wallet
{
    public decimal Balance { get; set; }
    public string Currency { get; init; } = "NGN";
}

public sealed class Patient
{
    public Guid Id { get; init; }
    public string Code { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public Wallet Wallet { get; init; } = new();
}

public sealed class Appointment
{
    public Guid Id { get; init; }
    public Guid PatientId { get; init; }
    public Guid ClinicId { get; init; }
    public DateTime StartTime { get; set; }
    public string Status { get; set; } = "Scheduled";
    public string Type { get; set; } = string.Empty;
}

public sealed class InvoiceItem
{
    public string Description { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal LineTotal => Quantity * UnitPrice;
}

public sealed class Invoice
{
    public Guid Id { get; init; }
    public Guid AppointmentId { get; init; }
    public Guid PatientId { get; init; }
    public Guid ClinicId { get; init; }
    public DateTime CreatedAt { get; init; }
    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal Total { get; set; }
    public string Currency { get; set; } = "NGN";
    public string Status { get; set; } = "Unpaid";
    public List<InvoiceItem> Items { get; init; } = new();
}

public sealed class Payment
{
    public Guid Id { get; init; }
    public Guid InvoiceId { get; init; }
    public decimal Amount { get; init; }
    public string Method { get; init; } = "Wallet";
    public DateTime PaidAt { get; init; }
}

public sealed class PaymentBundle
{
    public Invoice Invoice { get; init; } = new();
    public Payment Payment { get; init; } = new();
    public Patient Patient { get; init; } = new();
}

public sealed class UserAccount
{
    public Guid Id { get; init; }
    public string Email { get; init; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
}

public sealed class UserRoleAssignment
{
    public Guid UserId { get; init; }
    public string Role { get; init; } = string.Empty;
    public string FacilityId { get; init; } = string.Empty;
}


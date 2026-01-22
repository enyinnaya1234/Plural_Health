using System.Text.Json;
using PluralHealth.Api.Models;

namespace PluralHealth.Api.Services;

public sealed class InMemoryDataStore
{
    private readonly object _lock = new();
    private int _patientSequence = 1000;
    private readonly string _authStorePath;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true
    };

    public List<Clinic> Clinics { get; } = new();
    public List<Patient> Patients { get; } = new();
    public List<Appointment> Appointments { get; } = new();
    public List<Invoice> Invoices { get; } = new();
    public List<Payment> Payments { get; } = new();
    public List<UserAccount> Users { get; } = new();
    public List<UserRoleAssignment> RoleAssignments { get; } = new();

    public InMemoryDataStore()
    {
        _authStorePath = Path.Combine(AppContext.BaseDirectory, "data", "auth-store.json");
        SeedDomainData();
        LoadAuthState();
        EnsureAdminUser();
    }

    public IEnumerable<RecordDto> GetRecords(
        Guid facilityId,
        DateTime start,
        DateTime end,
        Guid? clinicId,
        string? search,
        bool sortAscending)
    {
        lock (_lock)
        {
            var clinics = Clinics.Where(c => c.FacilityId == facilityId).ToList();
            var clinicIds = new HashSet<Guid>(clinics.Select(c => c.Id));

            var query = from appointment in Appointments
                where clinicIds.Contains(appointment.ClinicId)
                join patient in Patients on appointment.PatientId equals patient.Id
                join clinic in clinics on appointment.ClinicId equals clinic.Id
                select new RecordDto
                {
                    AppointmentId = appointment.Id,
                    PatientName = patient.FullName,
                    PatientCode = patient.Code,
                    PatientPhone = patient.Phone,
                    AppointmentTime = appointment.StartTime,
                    Status = appointment.Status,
                    Clinic = clinic.Name,
                    WalletBalance = patient.Wallet.Balance,
                    WalletCurrency = patient.Wallet.Currency
                };

            query = query.Where(r => r.AppointmentTime >= start && r.AppointmentTime < end);

            if (clinicId.HasValue)
            {
                var clinicName = clinics.FirstOrDefault(c => c.Id == clinicId.Value)?.Name;
                if (clinicName is not null)
                {
                    query = query.Where(r => r.Clinic == clinicName);
                }
                else
                {
                    query = Enumerable.Empty<RecordDto>().AsQueryable();
                }
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLowerInvariant();
                query = query.Where(r =>
                    r.PatientName.ToLowerInvariant().Contains(term) ||
                    r.PatientCode.ToLowerInvariant().Contains(term) ||
                    r.PatientPhone.ToLowerInvariant().Contains(term));
            }

            query = sortAscending
                ? query.OrderBy(r => r.AppointmentTime)
                : query.OrderByDescending(r => r.AppointmentTime);

            return query.ToList();
        }
    }

    public IReadOnlyList<AppointmentResponse> GetAppointments(Guid facilityId)
    {
        lock (_lock)
        {
            var clinics = Clinics.Where(c => c.FacilityId == facilityId).ToList();
            var clinicIds = new HashSet<Guid>(clinics.Select(c => c.Id));

            var query = from appointment in Appointments
                where clinicIds.Contains(appointment.ClinicId)
                join patient in Patients on appointment.PatientId equals patient.Id
                join clinic in clinics on appointment.ClinicId equals clinic.Id
                orderby appointment.StartTime
                select new AppointmentResponse
                {
                    AppointmentId = appointment.Id,
                    PatientName = patient.FullName,
                    PatientCode = patient.Code,
                    StartTime = appointment.StartTime,
                    Status = appointment.Status,
                    Clinic = clinic.Name
                };

            return query.ToList();
        }
    }

    public Result<AppointmentResponse> GetAppointment(Guid facilityId, Guid appointmentId)
    {
        lock (_lock)
        {
            var appointment = Appointments.FirstOrDefault(a => a.Id == appointmentId);
            if (appointment is null)
            {
                return Result<AppointmentResponse>.Fail("Appointment not found.");
            }

            var clinic = Clinics.FirstOrDefault(c => c.Id == appointment.ClinicId && c.FacilityId == facilityId);
            if (clinic is null)
            {
                return Result<AppointmentResponse>.Fail("Appointment not found for this facility.");
            }

            var patient = Patients.First(p => p.Id == appointment.PatientId);

            return Result<AppointmentResponse>.Ok(new AppointmentResponse
            {
                AppointmentId = appointment.Id,
                PatientName = patient.FullName,
                PatientCode = patient.Code,
                StartTime = appointment.StartTime,
                Status = appointment.Status,
                Clinic = clinic.Name,
                WalletBalance = patient.Wallet.Balance,
                WalletCurrency = patient.Wallet.Currency
            });
        }
    }

    public Result<ClinicDto> GetClinic(Guid facilityId, Guid clinicId)
    {
        lock (_lock)
        {
            var clinic = Clinics.FirstOrDefault(c => c.Id == clinicId && c.FacilityId == facilityId);
            if (clinic is null)
            {
                return Result<ClinicDto>.Fail("Clinic not found.");
            }

            return Result<ClinicDto>.Ok(new ClinicDto { Id = clinic.Id, Name = clinic.Name });
        }
    }

    public IReadOnlyList<Invoice> GetInvoices(Guid facilityId)
    {
        lock (_lock)
        {
            var clinicIds = new HashSet<Guid>(Clinics
                .Where(c => c.FacilityId == facilityId)
                .Select(c => c.Id));

            return Invoices
                .Where(i => clinicIds.Contains(i.ClinicId))
                .OrderByDescending(i => i.CreatedAt)
                .ToList();
        }
    }

    public Result<Invoice> GetInvoice(Guid facilityId, Guid invoiceId)
    {
        lock (_lock)
        {
            var invoice = Invoices.FirstOrDefault(i => i.Id == invoiceId);
            if (invoice is null)
            {
                return Result<Invoice>.Fail("Invoice not found.");
            }

            var clinic = Clinics.FirstOrDefault(c => c.Id == invoice.ClinicId && c.FacilityId == facilityId);
            if (clinic is null)
            {
                return Result<Invoice>.Fail("Invoice not found for this facility.");
            }

            return Result<Invoice>.Ok(invoice);
        }
    }

    public IReadOnlyList<UserAccount> GetUsersForFacility(Guid facilityId)
    {
        lock (_lock)
        {
            var facilityKey = facilityId.ToString();
            var userIds = new HashSet<Guid>(RoleAssignments
                .Where(r => r.FacilityId == facilityKey)
                .Select(r => r.UserId));

            return Users
                .Where(u => userIds.Contains(u.Id))
                .OrderBy(u => u.DisplayName)
                .ToList();
        }
    }

    public Result<UserAccount> GetUserForFacility(Guid facilityId, Guid userId)
    {
        lock (_lock)
        {
            var facilityKey = facilityId.ToString();
            var hasAssignment = RoleAssignments.Any(r => r.UserId == userId && r.FacilityId == facilityKey);
            if (!hasAssignment)
            {
                return Result<UserAccount>.Fail("User not found for this facility.");
            }

            var user = Users.FirstOrDefault(u => u.Id == userId);
            return user is null
                ? Result<UserAccount>.Fail("User not found.")
                : Result<UserAccount>.Ok(user);
        }
    }

    public IReadOnlyList<UserRoleAssignment> GetRoleAssignmentsForUser(Guid facilityId, Guid userId)
    {
        lock (_lock)
        {
            var facilityKey = facilityId.ToString();
            return RoleAssignments
                .Where(r => r.FacilityId == facilityKey && r.UserId == userId)
                .OrderBy(r => r.Role)
                .ToList();
        }
    }

    public IReadOnlyList<UserRoleAssignment> GetRoleAssignmentsForFacility(Guid facilityId)
    {
        lock (_lock)
        {
            var facilityKey = facilityId.ToString();
            return RoleAssignments
                .Where(r => r.FacilityId == facilityKey)
                .OrderBy(r => r.Role)
                .ToList();
        }
    }

    public Result<Appointment> CreateAppointment(Guid facilityId, CreateAppointmentRequest request)
    {
        lock (_lock)
        {
            var clinic = Clinics.FirstOrDefault(c => c.Id == request.ClinicId && c.FacilityId == facilityId);
            if (clinic is null)
            {
                return Result<Appointment>.Fail("Clinic not found for this facility.");
            }

            var patient = FindOrCreatePatient(request);

            var appointment = new Appointment
            {
                Id = Guid.NewGuid(),
                PatientId = patient.Id,
                ClinicId = clinic.Id,
                StartTime = request.StartTime,
                Status = "Scheduled",
                Type = request.AppointmentType
            };

            Appointments.Add(appointment);
            return Result<Appointment>.Ok(appointment);
        }
    }

    public Result<Invoice> CreateInvoice(Guid facilityId, CreateInvoiceRequest request)
    {
        lock (_lock)
        {
            var appointment = Appointments.FirstOrDefault(a => a.Id == request.AppointmentId);
            if (appointment is null)
            {
                return Result<Invoice>.Fail("Appointment not found.");
            }

            var clinic = Clinics.FirstOrDefault(c => c.Id == appointment.ClinicId && c.FacilityId == facilityId);
            if (clinic is null)
            {
                return Result<Invoice>.Fail("Clinic not found for this facility.");
            }

            if (Invoices.Any(i => i.AppointmentId == appointment.Id && i.Status != "Cancelled"))
            {
                return Result<Invoice>.Fail("An invoice already exists for this appointment.");
            }

            if (request.Items.Count == 0)
            {
                return Result<Invoice>.Fail("Invoice must contain at least one item.");
            }

            if (request.Items.Any(item => string.IsNullOrWhiteSpace(item.Description)))
            {
                return Result<Invoice>.Fail("Invoice items must include a description.");
            }

            if (request.Items.Any(item => item.Quantity <= 0))
            {
                return Result<Invoice>.Fail("Invoice item quantities must be greater than zero.");
            }

            if (request.Items.Any(item => item.UnitPrice < 0))
            {
                return Result<Invoice>.Fail("Invoice item prices must be zero or higher.");
            }

            var patient = Patients.First(p => p.Id == appointment.PatientId);
            var subtotal = request.Items.Sum(i => i.Quantity * i.UnitPrice);
            var discountPercent = request.DiscountPercent ?? 0m;
            if (discountPercent < 0m || discountPercent > 100m)
            {
                return Result<Invoice>.Fail("Discount percent must be between 0 and 100.");
            }

            var discount = Math.Round(subtotal * (discountPercent / 100m), 2);
            var total = subtotal - discount;

            var invoice = new Invoice
            {
                Id = Guid.NewGuid(),
                AppointmentId = appointment.Id,
                PatientId = appointment.PatientId,
                ClinicId = appointment.ClinicId,
                CreatedAt = DateTime.UtcNow,
                Subtotal = subtotal,
                DiscountAmount = discount,
                Total = total,
                Currency = patient.Wallet.Currency,
                Status = "Unpaid",
                Items = request.Items.Select(i => new InvoiceItem
                {
                    Description = i.Description,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice
                }).ToList()
            };

            Invoices.Add(invoice);
            return Result<Invoice>.Ok(invoice);
        }
    }

    public Result<PaymentBundle> PayInvoice(Guid facilityId, Guid invoiceId, decimal? amount)
    {
        lock (_lock)
        {
            var invoice = Invoices.FirstOrDefault(i => i.Id == invoiceId);
            if (invoice is null)
            {
                return Result<PaymentBundle>.Fail("Invoice not found.");
            }

            var clinic = Clinics.FirstOrDefault(c => c.Id == invoice.ClinicId && c.FacilityId == facilityId);
            if (clinic is null)
            {
                return Result<PaymentBundle>.Fail("Clinic not found for this facility.");
            }

            if (invoice.Status == "AwaitingVitals")
            {
                return Result<PaymentBundle>.Fail("Invoice is already paid and awaiting vitals.");
            }

            var patient = Patients.First(p => p.Id == invoice.PatientId);
            var chargeAmount = amount ?? invoice.Total;
            if (chargeAmount != invoice.Total)
            {
                return Result<PaymentBundle>.Fail("Wallet payments must cover the full invoice amount.");
            }

            if (patient.Wallet.Balance < chargeAmount)
            {
                return Result<PaymentBundle>.Fail("Insufficient wallet balance.");
            }

            patient.Wallet.Balance -= chargeAmount;
            invoice.Status = "AwaitingVitals";

            var appointment = Appointments.First(a => a.Id == invoice.AppointmentId);
            appointment.Status = "AwaitingVitals";

            var payment = new Payment
            {
                Id = Guid.NewGuid(),
                InvoiceId = invoice.Id,
                Amount = chargeAmount,
                PaidAt = DateTime.UtcNow
            };

            Payments.Add(payment);
            return Result<PaymentBundle>.Ok(new PaymentBundle
            {
                Invoice = invoice,
                Payment = payment,
                Patient = patient
            });
        }
    }

    private Patient FindOrCreatePatient(CreateAppointmentRequest request)
    {
        var patient = Patients.FirstOrDefault(p =>
            (!string.IsNullOrWhiteSpace(request.PatientCode) && p.Code == request.PatientCode) ||
            (!string.IsNullOrWhiteSpace(request.PatientPhone) && p.Phone == request.PatientPhone));

        if (patient is not null)
        {
            if (!string.IsNullOrWhiteSpace(request.PatientName))
            {
                patient.FullName = request.PatientName;
            }

            if (!string.IsNullOrWhiteSpace(request.PatientPhone))
            {
                patient.Phone = request.PatientPhone;
            }

            return patient;
        }

        var code = request.PatientCode ?? $"P{_patientSequence++}";
        var newPatient = new Patient
        {
            Id = Guid.NewGuid(),
            Code = code,
            FullName = request.PatientName,
            Phone = request.PatientPhone,
            Wallet = new Wallet
            {
                Balance = 150m,
                Currency = "NGN"
            }
        };

        Patients.Add(newPatient);
        return newPatient;
    }

    private void SeedDomainData()
    {
        var facilityId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var otherFacilityId = Guid.Parse("22222222-2222-2222-2222-222222222222");

        var clinicA = new Clinic { Id = Guid.NewGuid(), Name = "Main Clinic", FacilityId = facilityId };
        var clinicB = new Clinic { Id = Guid.NewGuid(), Name = "Annex Clinic", FacilityId = facilityId };
        var clinicOther = new Clinic { Id = Guid.NewGuid(), Name = "Other Facility Clinic", FacilityId = otherFacilityId };

        Clinics.AddRange(new[] { clinicA, clinicB, clinicOther });

        var patient1 = new Patient
        {
            Id = Guid.NewGuid(),
            Code = "P1001",
            FullName = "Amara Okoye",
            Phone = "555-0101",
            Wallet = new Wallet { Balance = 220m, Currency = "NGN" }
        };

        var patient2 = new Patient
        {
            Id = Guid.NewGuid(),
            Code = "P1002",
            FullName = "Owen Carter",
            Phone = "555-0202",
            Wallet = new Wallet { Balance = 90m, Currency = "NGN" }
        };

        Patients.AddRange(new[] { patient1, patient2 });

        Appointments.AddRange(new[]
        {
            new Appointment
            {
                Id = Guid.NewGuid(),
                PatientId = patient1.Id,
                ClinicId = clinicA.Id,
                StartTime = DateTime.Today.AddHours(9),
                Status = "Scheduled",
                Type = "Consultation"
            },
            new Appointment
            {
                Id = Guid.NewGuid(),
                PatientId = patient2.Id,
                ClinicId = clinicB.Id,
                StartTime = DateTime.Today.AddHours(11),
                Status = "Scheduled",
                Type = "Follow-up"
            }
        });

    }

    public Result<string> GetDefaultFacilityId()
    {
        var facilityId = Clinics.FirstOrDefault()?.FacilityId ?? Guid.Empty;
        if (facilityId == Guid.Empty)
        {
            return Result<string>.Fail("No facilities are configured.");
        }

        return Result<string>.Ok(facilityId.ToString());
    }

    private void EnsureAdminUser()
    {
        lock (_lock)
        {
            var facilityResult = GetDefaultFacilityId();
            if (!facilityResult.Success || string.IsNullOrWhiteSpace(facilityResult.Value))
            {
                return;
            }

            var facilityId = facilityResult.Value;
            var adminUser = Users.FirstOrDefault(u =>
                u.Email.Equals("admin@pluralhealth.local", StringComparison.OrdinalIgnoreCase));

            if (adminUser is null)
            {
                adminUser = new UserAccount
                {
                    Id = Guid.NewGuid(),
                    Email = "admin@pluralhealth.local",
                    DisplayName = "Default Admin",
                    PasswordHash = HashPassword("Admin@123")
                };

                Users.Add(adminUser);
            }

            var hasAdminRole = RoleAssignments.Any(r =>
                r.UserId == adminUser.Id &&
                r.FacilityId == facilityId &&
                r.Role.Equals("Admin", StringComparison.OrdinalIgnoreCase));

            if (!hasAdminRole)
            {
                RoleAssignments.Add(new UserRoleAssignment
                {
                    UserId = adminUser.Id,
                    Role = "Admin",
                    FacilityId = facilityId
                });
            }

            SaveAuthState();
        }
    }

    public Result<UserAccount> RegisterUser(RegisterRequest request)
    {
        lock (_lock)
        {
            if (Users.Any(u => u.Email.Equals(request.Email, StringComparison.OrdinalIgnoreCase)))
            {
                return Result<UserAccount>.Fail("User already exists.");
            }

            var user = new UserAccount
            {
                Id = Guid.NewGuid(),
                Email = request.Email.Trim(),
                DisplayName = request.DisplayName.Trim(),
                PasswordHash = HashPassword(request.Password)
            };

            Users.Add(user);
            SaveAuthState();
            return Result<UserAccount>.Ok(user);
        }
    }

    public Result<UserAccount> ValidateUser(LoginRequest request)
    {
        lock (_lock)
        {
            var user = Users.FirstOrDefault(u =>
                u.Email.Equals(request.Email, StringComparison.OrdinalIgnoreCase));
            if (user is null || !VerifyPassword(request.Password, user.PasswordHash))
            {
                return Result<UserAccount>.Fail("Invalid email or password.");
            }

            return Result<UserAccount>.Ok(user);
        }
    }

    public Result<UserAccount> GetUserByEmail(string email)
    {
        lock (_lock)
        {
            var user = Users.FirstOrDefault(u =>
                u.Email.Equals(email, StringComparison.OrdinalIgnoreCase));
            if (user is null)
            {
                return Result<UserAccount>.Fail("User not found.");
            }

            return Result<UserAccount>.Ok(user);
        }
    }

    public Result<UserRoleAssignment> AssignRole(AssignRoleRequest request)
    {
        lock (_lock)
        {
            var user = Users.FirstOrDefault(u =>
                u.Email.Equals(request.Email, StringComparison.OrdinalIgnoreCase));
            if (user is null)
            {
                return Result<UserRoleAssignment>.Fail("User not found.");
            }

            if (string.IsNullOrWhiteSpace(request.FacilityId) || string.IsNullOrWhiteSpace(request.Role))
            {
                return Result<UserRoleAssignment>.Fail("Facility and role are required.");
            }

            var normalizedResult = NormalizeFacilityId(request.FacilityId);
            if (!normalizedResult.Success || string.IsNullOrWhiteSpace(normalizedResult.Value))
            {
                return Result<UserRoleAssignment>.Fail(normalizedResult.Error ?? "Facility is invalid.");
            }

            var normalizedFacilityId = normalizedResult.Value;
            var existing = RoleAssignments.FirstOrDefault(r =>
                r.UserId == user.Id &&
                r.FacilityId == normalizedFacilityId &&
                r.Role.Equals(request.Role, StringComparison.OrdinalIgnoreCase));

            if (existing is not null)
            {
                return Result<UserRoleAssignment>.Ok(existing);
            }

            var assignment = new UserRoleAssignment
            {
                UserId = user.Id,
                FacilityId = normalizedFacilityId,
                Role = request.Role.Trim()
            };

            RoleAssignments.Add(assignment);
            SaveAuthState();
            return Result<UserRoleAssignment>.Ok(assignment);
        }
    }

    public static Result<string> NormalizeFacilityId(string facilityId)
    {
        if (!Guid.TryParse(facilityId, out var parsed))
        {
            return Result<string>.Fail("Facility must be a valid GUID.");
        }

        return Result<string>.Ok(parsed.ToString());
    }

    public Result<UserRoleAssignment> GetRoleAssignment(Guid userId, string facilityId)
    {
        lock (_lock)
        {
            if (string.IsNullOrWhiteSpace(facilityId))
            {
                return Result<UserRoleAssignment>.Fail("Facility is required.");
            }

            var normalizedResult = NormalizeFacilityId(facilityId);
            if (!normalizedResult.Success || string.IsNullOrWhiteSpace(normalizedResult.Value))
            {
                return Result<UserRoleAssignment>.Fail(normalizedResult.Error ?? "Facility is invalid.");
            }

            var normalizedFacilityId = normalizedResult.Value;
            var assignment = RoleAssignments.FirstOrDefault(r =>
                r.UserId == userId &&
                r.FacilityId == normalizedFacilityId);

            return assignment is null
                ? Result<UserRoleAssignment>.Fail("User has no role assignment.")
                : Result<UserRoleAssignment>.Ok(assignment);
        }
    }

    public static string HashPassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            return string.Empty;
        }

        return Convert.ToBase64String(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(password)));
    }

    public static bool VerifyPassword(string password, string hash)
        => HashPassword(password) == hash;


    private void LoadAuthState()
    {
        lock (_lock)
        {
            if (!File.Exists(_authStorePath))
            {
                return;
            }

            var json = File.ReadAllText(_authStorePath);
            var state = JsonSerializer.Deserialize<PersistedAuthState>(json);
            if (state is null)
            {
                return;
            }

            Users.Clear();
            RoleAssignments.Clear();
            Users.AddRange(state.Users);
            RoleAssignments.AddRange(state.RoleAssignments);
        }
    }

    private void SaveAuthState()
    {
        lock (_lock)
        {
            var directory = Path.GetDirectoryName(_authStorePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var state = new PersistedAuthState
            {
                Users = Users.ToList(),
                RoleAssignments = RoleAssignments.ToList()
            };

            var json = JsonSerializer.Serialize(state, _jsonOptions);
            File.WriteAllText(_authStorePath, json);
        }
    }

    private sealed class PersistedAuthState
    {
        public List<UserAccount> Users { get; init; } = new();
        public List<UserRoleAssignment> RoleAssignments { get; init; } = new();
    }
}


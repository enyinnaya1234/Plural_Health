using PluralHealth.Api.Models;

namespace PluralHealth.Api.Services;

public sealed class AppointmentsService
{
    private readonly InMemoryDataStore _store;
    private readonly ILogger<AppointmentsService> _logger;
    private const int DefaultPageSize = 20;

    public AppointmentsService(InMemoryDataStore store, ILogger<AppointmentsService> logger)
    {
        _store = store;
        _logger = logger;
    }

    public Result<AppointmentResponse> CreateAppointment(Guid facilityId, CreateAppointmentRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.PatientName) ||
            string.IsNullOrWhiteSpace(request.PatientPhone) ||
            request.ClinicId == Guid.Empty ||
            request.StartTime == default ||
            string.IsNullOrWhiteSpace(request.AppointmentType))
        {
            return Result<AppointmentResponse>.Fail("Patient, clinic, time, and appointment type are required.");
        }

        var appointmentResult = _store.CreateAppointment(facilityId, request);
        if (!appointmentResult.Success || appointmentResult.Value is null)
        {
            return Result<AppointmentResponse>.Fail(appointmentResult.Error ?? "Unable to create appointment.");
        }

        var appointment = appointmentResult.Value;
        var clinic = _store.Clinics.First(c => c.Id == appointment.ClinicId);
        var patient = _store.Patients.First(p => p.Id == appointment.PatientId);

        _logger.LogInformation("Appointment created for patient {PatientCode}", patient.Code);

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

    public Result<PagedResponse<AppointmentResponse>> GetAppointments(Guid facilityId, int? page, int? pageSize)
    {
        try
        {
            _logger.LogInformation("Appointments list loaded for facility {FacilityId}", facilityId);
            var appointments = _store.GetAppointments(facilityId).ToList();
            var resolvedPage = Math.Max(1, page.GetValueOrDefault(1));
            var resolvedPageSize = Math.Max(1, pageSize.GetValueOrDefault(DefaultPageSize));
            var total = appointments.Count;
            var items = appointments
                .Skip((resolvedPage - 1) * resolvedPageSize)
                .Take(resolvedPageSize)
                .ToList();

            return Result<PagedResponse<AppointmentResponse>>.Ok(new PagedResponse<AppointmentResponse>
            {
                Page = resolvedPage,
                PageSize = resolvedPageSize,
                TotalCount = total,
                Items = items,
                Message = items.Count == 0 ? "No appointments found." : null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading appointments for facility {FacilityId}", facilityId);
            return Result<PagedResponse<AppointmentResponse>>.Fail("Unable to load appointments. Please try again.");
        }
    }

    public Result<AppointmentResponse> GetAppointment(Guid facilityId, Guid appointmentId)
    {
        try
        {
            return _store.GetAppointment(facilityId, appointmentId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading appointment {AppointmentId} for facility {FacilityId}", appointmentId, facilityId);
            return Result<AppointmentResponse>.Fail("Unable to load appointment. Please try again.");
        }
    }
}


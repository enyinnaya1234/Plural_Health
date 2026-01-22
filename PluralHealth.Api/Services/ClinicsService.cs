using PluralHealth.Api.Models;

namespace PluralHealth.Api.Services;

public sealed class ClinicsService
{
    private readonly InMemoryDataStore _store;
    private readonly ILogger<ClinicsService> _logger;
    private const int DefaultPageSize = 20;

    public ClinicsService(InMemoryDataStore store, ILogger<ClinicsService> logger)
    {
        _store = store;
        _logger = logger;
    }

    public Result<PagedResponse<ClinicDto>> GetClinics(Guid facilityId, int? page, int? pageSize)
    {
        try
        {
            _logger.LogInformation("Clinics list loaded for facility {FacilityId}", facilityId);

            var clinics = _store.Clinics
                .Where(c => c.FacilityId == facilityId)
                .Select(c => new ClinicDto { Id = c.Id, Name = c.Name })
                .ToList();

            var resolvedPage = Math.Max(1, page.GetValueOrDefault(1));
            var resolvedPageSize = Math.Max(1, pageSize.GetValueOrDefault(DefaultPageSize));
            var total = clinics.Count;
            var items = clinics
                .Skip((resolvedPage - 1) * resolvedPageSize)
                .Take(resolvedPageSize)
                .ToList();

            return Result<PagedResponse<ClinicDto>>.Ok(new PagedResponse<ClinicDto>
            {
                Page = resolvedPage,
                PageSize = resolvedPageSize,
                TotalCount = total,
                Items = items,
                Message = items.Count == 0 ? "No clinics found." : null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading clinics for facility {FacilityId}", facilityId);
            return Result<PagedResponse<ClinicDto>>.Fail("Unable to load clinics. Please try again.");
        }
    }

    public Result<ClinicDto> GetClinic(Guid facilityId, Guid clinicId)
    {
        try
        {
            return _store.GetClinic(facilityId, clinicId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading clinic {ClinicId} for facility {FacilityId}", clinicId, facilityId);
            return Result<ClinicDto>.Fail("Unable to load clinic. Please try again.");
        }
    }
}


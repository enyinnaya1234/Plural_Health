using PluralHealth.Api.Models;

namespace PluralHealth.Api.Services;

public sealed class RecordsService
{
    public const int DefaultPageSize = 20;

    private readonly InMemoryDataStore _store;
    private readonly ILogger<RecordsService> _logger;

    public RecordsService(InMemoryDataStore store, ILogger<RecordsService> logger)
    {
        _store = store;
        _logger = logger;
    }

    public Result<PagedResponse<RecordDto>> GetRecords(
        Guid facilityId,
        DateTime? start,
        DateTime? end,
        Guid? clinicId,
        string? search,
        string? sort = "asc",
        int? page = 1,
        int? pageSize = 20)
    {
        try
        {
            var defaultStart = DateTime.Today;
            var defaultEnd = DateTime.Today.AddDays(1);
            var resolvedStart = start ?? defaultStart;
            var resolvedEnd = end ?? defaultEnd;
            var resolvedPage = Math.Max(1, page.GetValueOrDefault(1));
            var resolvedPageSize = Math.Max(1, pageSize.GetValueOrDefault(DefaultPageSize));
            var sortAscending = sort?.Trim().ToLowerInvariant() switch
            {
                "desc" or "descending" => false,
                "asc" or "ascending" => true,
                _ => true
            };

            _logger.LogInformation("Records list loaded for facility {FacilityId}", facilityId);

            if (clinicId.HasValue || resolvedStart != defaultStart || resolvedEnd != defaultEnd)
            {
                _logger.LogInformation("Filter applied for records list");
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                _logger.LogInformation("Search executed for records list");
            }

            var records = _store.GetRecords(
                facilityId,
                resolvedStart,
                resolvedEnd,
                clinicId,
                search,
                sortAscending).ToList();

            var total = records.Count;
            var items = records
                .Skip((resolvedPage - 1) * resolvedPageSize)
                .Take(resolvedPageSize)
                .ToList();

            return Result<PagedResponse<RecordDto>>.Ok(new PagedResponse<RecordDto>
            {
                Page = resolvedPage,
                PageSize = resolvedPageSize,
                TotalCount = total,
                Items = items,
                Message = items.Count == 0 ? "No records found for the selected filters." : null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading records for facility {FacilityId}", facilityId);
            return Result<PagedResponse<RecordDto>>.Fail("Unable to load records. Please try again.");
        }
    }
}


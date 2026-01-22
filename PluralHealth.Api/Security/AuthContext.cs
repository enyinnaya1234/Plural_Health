namespace PluralHealth.Api.Security;

public sealed record AuthContext(Guid UserId, Guid FacilityId, string Role);


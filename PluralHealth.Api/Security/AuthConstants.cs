namespace PluralHealth.Api.Security;

public static class AuthConstants
{
    public const string AuthorizationHeader = "Authorization";
    public const string BearerPrefix = "Bearer ";
    public const string FacilityContextKey = "FacilityId";
    public const string RoleContextKey = "Role";
    public const string UserContextKey = "UserId";
    public const string FrontDeskRole = "FrontDesk";
    public const string AdminRole = "Admin";
    public const string UnassignedRole = "Unassigned";
    public const string FacilityClaimType = "facilityId";
}


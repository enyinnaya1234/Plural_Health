using PluralHealth.Api.Models;
using PluralHealth.Api.Security;

namespace PluralHealth.Api.Services;

public sealed class AuthService
{
    private readonly InMemoryDataStore _store;
    private readonly JwtTokenService _jwtTokenService;
    private readonly ILogger<AuthService> _logger;

    public AuthService(InMemoryDataStore store, JwtTokenService jwtTokenService, ILogger<AuthService> logger)
    {
        _store = store;
        _jwtTokenService = jwtTokenService;
        _logger = logger;
    }

    public Result<AuthResponse> Register(RegisterRequest request)
    {
        var validation = ValidateRegister(request);
        if (!validation.Success)
        {
            return Result<AuthResponse>.Fail(validation.Error ?? "Invalid request.");
        }

        var userResult = _store.RegisterUser(request);
        if (!userResult.Success || userResult.Value is null)
        {
            return Result<AuthResponse>.Fail(userResult.Error ?? "Failed to register user.");
        }

        var facilityId = request.FacilityId;
        var role = request.Role!.Trim();

        var assignmentResult = _store.AssignRole(new AssignRoleRequest
        {
            Email = userResult.Value.Email,
            Role = role,
            FacilityId = facilityId
        });

        if (!assignmentResult.Success)
        {
            return Result<AuthResponse>.Fail(assignmentResult.Error ?? "Failed to assign role.");
        }

        var tokenResponse = _jwtTokenService.CreateToken(userResult.Value, facilityId, role);
        return tokenResponse.Success && tokenResponse.Value is not null
            ? Result<AuthResponse>.Ok(tokenResponse.Value)
            : Result<AuthResponse>.Fail(tokenResponse.Error ?? "Failed to issue token.");
    }

    public Result<AuthResponse> Login(LoginRequest request)
    {
        var validation = ValidateLogin(request);
        if (!validation.Success)
        {
            return Result<AuthResponse>.Fail(validation.Error ?? "Invalid request.");
        }

        var userResult = _store.ValidateUser(request);
        if (!userResult.Success || userResult.Value is null)
        {
            return Result<AuthResponse>.Fail(userResult.Error ?? "Invalid email or password.");
        }

        var assignmentResult = _store.GetRoleAssignment(userResult.Value.Id, request.FacilityId);
        if (!assignmentResult.Success || assignmentResult.Value is null)
        {
            return Result<AuthResponse>.Fail(assignmentResult.Error ?? "User has no role assignment.");
        }

        var tokenResponse = _jwtTokenService.CreateToken(
            userResult.Value,
            assignmentResult.Value.FacilityId,
            assignmentResult.Value.Role);
        return tokenResponse.Success && tokenResponse.Value is not null
            ? Result<AuthResponse>.Ok(tokenResponse.Value)
            : Result<AuthResponse>.Fail(tokenResponse.Error ?? "Failed to issue token.");
    }

    public Result<AuthResponse> AssignRole(AssignRoleRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Role) ||
            string.IsNullOrEmpty(request.FacilityId))
        {
            return Result<AuthResponse>.Fail("Email, role, and facility are required.");
        }

        var assignmentResult = _store.AssignRole(request);
        if (!assignmentResult.Success || assignmentResult.Value is null)
        {
            return Result<AuthResponse>.Fail(assignmentResult.Error ?? "Failed to assign role.");
        }

        var userResult = _store.GetUserByEmail(request.Email);
        if (!userResult.Success || userResult.Value is null)
        {
            return Result<AuthResponse>.Fail(userResult.Error ?? "User not found.");
        }

        var tokenResponse = _jwtTokenService.CreateToken(
            userResult.Value,
            assignmentResult.Value.FacilityId,
            assignmentResult.Value.Role);
        return tokenResponse.Success && tokenResponse.Value is not null
            ? Result<AuthResponse>.Ok(tokenResponse.Value)
            : Result<AuthResponse>.Fail(tokenResponse.Error ?? "Failed to issue token.");
    }

    public Result<PagedResponse<UserDto>> GetUsers(Guid facilityId, int? page, int? pageSize)
    {
        try
        {
            _logger.LogInformation("Users list loaded for facility {FacilityId}", facilityId);

            var users = _store.GetUsersForFacility(facilityId)
                .Select(user => new UserDto
                {
                    UserId = user.Id,
                    Email = user.Email,
                    DisplayName = user.DisplayName
                })
                .ToList();

            var resolvedPage = Math.Max(1, page.GetValueOrDefault(1));
            var resolvedPageSize = Math.Max(1, pageSize.GetValueOrDefault(RecordsService.DefaultPageSize));
            var total = users.Count;
            var items = users
                .Skip((resolvedPage - 1) * resolvedPageSize)
                .Take(resolvedPageSize)
                .ToList();

            return Result<PagedResponse<UserDto>>.Ok(new PagedResponse<UserDto>
            {
                Page = resolvedPage,
                PageSize = resolvedPageSize,
                TotalCount = total,
                Items = items,
                Message = items.Count == 0 ? "No users found." : null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading users for facility {FacilityId}", facilityId);
            return Result<PagedResponse<UserDto>>.Fail("Unable to load users. Please try again.");
        }
    }

    public Result<UserDto> GetUser(Guid facilityId, Guid userId)
    {
        try
        {
            var userResult = _store.GetUserForFacility(facilityId, userId);
            if (!userResult.Success || userResult.Value is null)
            {
                return Result<UserDto>.Fail(userResult.Error ?? "User not found.");
            }

            return Result<UserDto>.Ok(new UserDto
            {
                UserId = userResult.Value.Id,
                Email = userResult.Value.Email,
                DisplayName = userResult.Value.DisplayName
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading user {UserId} for facility {FacilityId}", userId, facilityId);
            return Result<UserDto>.Fail("Unable to load user. Please try again.");
        }
    }

    public Result<PagedResponse<RoleAssignmentDto>> GetRoleAssignments(Guid facilityId, int? page, int? pageSize)
    {
        try
        {
            _logger.LogInformation("Role assignments loaded for facility {FacilityId}", facilityId);

            var assignments = _store.GetRoleAssignmentsForFacility(facilityId);
            var usersById = _store.Users.ToDictionary(u => u.Id, u => u);

            var response = assignments.Select(assignment =>
            {
                usersById.TryGetValue(assignment.UserId, out var user);
                return new RoleAssignmentDto
                {
                    UserId = assignment.UserId,
                    Email = user?.Email ?? string.Empty,
                    Role = assignment.Role,
                    FacilityId = assignment.FacilityId
                };
            }).ToList();

            var resolvedPage = Math.Max(1, page.GetValueOrDefault(1));
            var resolvedPageSize = Math.Max(1, pageSize.GetValueOrDefault(RecordsService.DefaultPageSize));
            var total = response.Count;
            var items = response
                .Skip((resolvedPage - 1) * resolvedPageSize)
                .Take(resolvedPageSize)
                .ToList();

            return Result<PagedResponse<RoleAssignmentDto>>.Ok(new PagedResponse<RoleAssignmentDto>
            {
                Page = resolvedPage,
                PageSize = resolvedPageSize,
                TotalCount = total,
                Items = items,
                Message = items.Count == 0 ? "No roles found." : null
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading role assignments for facility {FacilityId}", facilityId);
            return Result<PagedResponse<RoleAssignmentDto>>.Fail("Unable to load roles. Please try again.");
        }
    }

    public Result<IReadOnlyList<RoleAssignmentDto>> GetRoleAssignments(Guid facilityId, Guid userId)
    {
        try
        {
            var assignments = _store.GetRoleAssignmentsForUser(facilityId, userId);
            var user = _store.Users.FirstOrDefault(u => u.Id == userId);

            var response = assignments.Select(assignment => new RoleAssignmentDto
            {
                UserId = assignment.UserId,
                Email = user?.Email ?? string.Empty,
                Role = assignment.Role,
                FacilityId = assignment.FacilityId
            }).ToList();

            return Result<IReadOnlyList<RoleAssignmentDto>>.Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading roles for user {UserId} in facility {FacilityId}", userId, facilityId);
            return Result<IReadOnlyList<RoleAssignmentDto>>.Fail("Unable to load roles. Please try again.");
        }
    }

    private static Result ValidateRegister(RegisterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Password) ||
            string.IsNullOrWhiteSpace(request.DisplayName))
        {
            return Result.Fail("Email, password, and display name are required.");
        }

        if (string.IsNullOrEmpty(request.FacilityId))
        {
            return Result.Fail("Facility is required for signup.");
        }

        if (string.IsNullOrWhiteSpace(request.Role))
        {
            return Result.Fail("Role is required for signup.");
        }

        return Result.Ok();
    }

    private static Result ValidateLogin(LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return Result.Fail("Email and password are required.");
        }

        if (string.IsNullOrWhiteSpace(request.FacilityId))
        {
            return Result.Fail("Facility is required for login.");
        }

        return Result.Ok();
    }
}


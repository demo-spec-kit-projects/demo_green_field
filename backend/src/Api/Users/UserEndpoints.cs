using Api.Authorization;
using Api.ProblemDetails;
using Application.Users;
using Domain.Users;

namespace Api.Users;

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var users = endpoints.MapGroup("/api/v1/tenants/{tenantId:guid}/users");
        users.MapGet("", List).WithMetadata(new RequireAuthorizationAttribute("users", "read"));
        users.MapPost("", Create).WithMetadata(new RequireAuthorizationAttribute("users", "create"));
        users.MapGet("/{userId:guid}", Get).WithMetadata(new RequireAuthorizationAttribute("users", "read"));
        users.MapPatch("/{userId:guid}", Update).WithMetadata(new RequireAuthorizationAttribute("users", "update"));
        users.MapDelete("/{userId:guid}", Remove).WithMetadata(new RequireAuthorizationAttribute("users", "delete"));
        return endpoints;
    }

    private static async Task<IResult> List(Guid tenantId, string? cursor, int? pageSize, string? search, UserStatus? status, UserLifecycleService service, CancellationToken cancellationToken)
    {
        var page = await service.ListAsync(tenantId, cursor, pageSize ?? 25, search, status, cancellationToken);
        return Results.Ok(new UserPageResponse(page.Items.Select(UserDtoMapping.ToResponse).ToArray(), page.NextCursor));
    }

    private static async Task<IResult> Create(Guid tenantId, CreateUserRequest request, string? idempotencyKey, UserLifecycleService service, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey)) return Results.BadRequest(new { code = "IDEMPOTENCY_KEY_REQUIRED" });
        var user = await service.CreateAsync(new CreateUserCommand(tenantId, request.ExternalSubject, request.Email, request.DisplayName), idempotencyKey, cancellationToken);
        return Results.Created($"/api/v1/tenants/{tenantId}/users/{user.Id}", UserDtoMapping.ToResponse(user));
    }

    private static async Task<IResult> Get(Guid tenantId, Guid userId, UserLifecycleService service, CancellationToken cancellationToken)
    {
        var user = await service.GetAsync(tenantId, userId, cancellationToken);
        return Results.Ok(UserDtoMapping.ToResponse(user));
    }

    private static async Task<IResult> Update(Guid tenantId, Guid userId, UpdateUserRequest request, string? idempotencyKey, string? ifMatch, UserLifecycleService service, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey)) return Results.BadRequest(new { code = "IDEMPOTENCY_KEY_REQUIRED" });
        if (!TryParseVersion(ifMatch, out var version)) return Results.StatusCode(StatusCodes.Status428PreconditionRequired);
        var user = await service.UpdateAsync(new UpdateUserCommand(tenantId, userId, request.DisplayName, request.Status, version), idempotencyKey, cancellationToken);
        return Results.Ok(UserDtoMapping.ToResponse(user));
    }

    private static async Task<IResult> Remove(Guid tenantId, Guid userId, string? idempotencyKey, string? ifMatch, UserLifecycleService service, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey)) return Results.BadRequest(new { code = "IDEMPOTENCY_KEY_REQUIRED" });
        if (!TryParseVersion(ifMatch, out var version)) return Results.StatusCode(StatusCodes.Status428PreconditionRequired);
        await service.RemoveAsync(tenantId, userId, version, idempotencyKey, cancellationToken);
        return Results.NoContent();
    }

    private static bool TryParseVersion(string? value, out long version)
    {
        value = value?.Trim().Trim('"');
        return long.TryParse(value, out version) && version > 0;
    }
}

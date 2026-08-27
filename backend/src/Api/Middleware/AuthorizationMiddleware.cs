using Application.Authorization;
using Api.Authorization;

namespace Api.Middleware;

public sealed class AuthorizationMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, AuthorizationEvaluator evaluator)
    {
        var requirement = context.GetEndpoint()?.Metadata.GetMetadata<RequireAuthorizationAttribute>();
        if (requirement is not null)
        {
            var tenantId = Guid.TryParse(context.Request.RouteValues["tenantId"]?.ToString(), out var parsed) ? parsed : (Guid?)null;
            var grants = await evaluator.LoadGrantsAsync(context.RequestAborted);
            if (!evaluator.IsAllowed(new AuthorizationRequest(requirement.Resource, requirement.Action, tenantId), grants))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new { code = "ACCESS_DENIED", traceId = context.TraceIdentifier });
                return;
            }
        }

        await next(context);
    }
}

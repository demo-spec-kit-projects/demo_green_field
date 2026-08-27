using Application.Authorization;

namespace Api.Middleware;

public sealed class AuthorizationMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, AuthorizationEvaluator evaluator)
    {
        if (context.Request.Path.StartsWithSegments("/api") && !evaluator.IsAllowed(new AuthorizationRequest("users", "read", null), []))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        await next(context);
    }
}

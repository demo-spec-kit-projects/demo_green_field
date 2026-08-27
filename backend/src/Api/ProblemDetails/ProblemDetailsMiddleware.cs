using Microsoft.AspNetCore.Mvc;
using Application.Common;
using Application.Users;

namespace Api.ProblemDetails;

public sealed class ProblemDetailsMiddleware(RequestDelegate next, ILogger<ProblemDetailsMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Unhandled request failure {TraceId}", context.TraceIdentifier);
            if (context.Response.HasStarted) throw;

            context.Response.Clear();
            var (status, code, detail) = exception switch
            {
                UserOperationException operation => (operation.Code switch
                {
                    ErrorCodes.Forbidden => StatusCodes.Status403Forbidden,
                    ErrorCodes.NotFound => StatusCodes.Status404NotFound,
                    ErrorCodes.Conflict => StatusCodes.Status409Conflict,
                    _ => StatusCodes.Status422UnprocessableEntity
                }, operation.Code, operation.Message),
                IdempotencyConflictException => (StatusCodes.Status409Conflict, ErrorCodes.Conflict, exception.Message),
                InvalidOperationException => (StatusCodes.Status409Conflict, ErrorCodes.Conflict, exception.Message),
                ArgumentException => (StatusCodes.Status422UnprocessableEntity, ErrorCodes.Validation, exception.Message),
                _ => (StatusCodes.Status500InternalServerError, "INTERNAL_ERROR", "Request failed.")
            };
            context.Response.StatusCode = status;
            await Write(context, code, detail);
        }
    }

    public static async Task Write(HttpContext context, string code, string detail)
    {
        var problem = new Microsoft.AspNetCore.Mvc.ProblemDetails
        {
            Type = $"https://example.invalid/problems/{code.ToLowerInvariant()}",
            Title = "Request failed.",
            Status = context.Response.StatusCode,
            Detail = detail
        };
        problem.Extensions["code"] = code;
        problem.Extensions["traceId"] = context.TraceIdentifier;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsJsonAsync(problem);
    }
}

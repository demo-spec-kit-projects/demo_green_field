namespace Application.Common;

public static class ErrorCodes
{
    public const string Unauthorized = "AUTH_REQUIRED";
    public const string Forbidden = "ACCESS_DENIED";
    public const string NotFound = "RESOURCE_NOT_VISIBLE";
    public const string Conflict = "CONCURRENCY_CONFLICT";
    public const string Validation = "VALIDATION_FAILED";
}

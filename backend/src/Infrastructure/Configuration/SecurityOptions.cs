namespace Infrastructure.Configuration;

public sealed class SecurityOptions
{
    public const string SectionName = "Security";

    public int ReauthenticationTtlMinutes { get; init; } = 10;
    public int AuditRetentionDays { get; init; } = 90;
}

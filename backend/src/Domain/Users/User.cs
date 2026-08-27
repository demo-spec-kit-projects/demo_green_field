using System.Net.Mail;
using Domain.Common;

namespace Domain.Users;

public enum UserStatus
{
    Invited,
    Active,
    Suspended,
    Locked,
    Removed
}

public sealed class User : Entity
{
    public User(Guid id, string externalSubject, string email, string displayName) : base(id)
    {
        ExternalSubject = Required(externalSubject, nameof(externalSubject));
        Email = NormalizeEmail(email);
        DisplayName = Required(displayName, nameof(displayName));
    }

    public string ExternalSubject { get; }
    public string Email { get; private set; }
    public string DisplayName { get; private set; }
    public UserStatus Status { get; private set; } = UserStatus.Invited;
    public DateTimeOffset? RemovedAt { get; private set; }

    public void UpdateProfile(string email, string displayName)
    {
        if (Status == UserStatus.Removed)
        {
            throw new InvalidOperationException("A removed user cannot be updated.");
        }

        Email = NormalizeEmail(email);
        DisplayName = Required(displayName, nameof(displayName));
        Touch();
    }

    public void TransitionTo(UserStatus next)
    {
        if (!IsAllowed(Status, next))
        {
            throw new InvalidOperationException($"Transition from {Status} to {next} is not allowed.");
        }

        Status = next;
        if (next == UserStatus.Removed)
        {
            RemovedAt = DateTimeOffset.UtcNow;
        }

        Touch();
    }

    public static bool IsAllowed(UserStatus current, UserStatus next) => (current, next) switch
    {
        (UserStatus.Invited, UserStatus.Active) => true,
        (UserStatus.Active, UserStatus.Suspended or UserStatus.Locked or UserStatus.Removed) => true,
        (UserStatus.Suspended, UserStatus.Active or UserStatus.Removed) => true,
        (UserStatus.Locked, UserStatus.Active or UserStatus.Removed) => true,
        _ => false
    };

    private void Touch()
    {
        UpdatedAt = DateTimeOffset.UtcNow;
        Version++;
    }

    private static string NormalizeEmail(string email)
    {
        var normalized = Required(email, nameof(email)).ToLowerInvariant();
        try
        {
            _ = new MailAddress(normalized);
        }
        catch (FormatException)
        {
            throw new ArgumentException("Email format is invalid.", nameof(email));
        }

        return normalized;
    }

    private static string Required(string value, string parameterName) => string.IsNullOrWhiteSpace(value)
        ? throw new ArgumentException("Value is required.", parameterName)
        : value.Trim();
}

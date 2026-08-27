namespace Infrastructure.Identity;

public interface IMfaCapabilityAdapter
{
    bool HasMfa(Guid actorId);
}

public sealed class ClaimsMfaCapabilityAdapter(IdentityContext identity) : IMfaCapabilityAdapter
{
    public bool HasMfa(Guid actorId) => identity.ActorId == actorId && identity.MfaAuthenticated;
}

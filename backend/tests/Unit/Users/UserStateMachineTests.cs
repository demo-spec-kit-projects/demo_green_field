using Domain.Users;

namespace Unit.Users;

public sealed class UserStateMachineTests
{
    [Fact]
    public void AllowsDocumentedTransitions()
    {
        Assert.True(User.IsAllowed(UserStatus.Invited, UserStatus.Active));
        Assert.True(User.IsAllowed(UserStatus.Active, UserStatus.Suspended));
        Assert.True(User.IsAllowed(UserStatus.Locked, UserStatus.Removed));
        Assert.False(User.IsAllowed(UserStatus.Removed, UserStatus.Active));
    }

    [Fact]
    public void RemovedUserIsTerminal()
    {
        var user = new User(Guid.NewGuid(), "subject", "person@example.com", "Person");
        user.TransitionTo(UserStatus.Active);
        user.TransitionTo(UserStatus.Removed);

        Assert.Throws<InvalidOperationException>(() => user.TransitionTo(UserStatus.Active));
    }
}

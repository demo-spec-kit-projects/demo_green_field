using Domain.Users;

namespace Unit.Users;

public sealed class UserValidationTests
{
    [Fact]
    public void NormalizesEmailForUniqueness()
    {
        var user = new User(Guid.NewGuid(), "subject", " PERSON@EXAMPLE.COM ", "Person");

        Assert.Equal("person@example.com", user.Email);
    }

    [Fact]
    public void RejectsInvalidEmail()
    {
        Assert.Throws<ArgumentException>(() => new User(Guid.NewGuid(), "subject", "invalid", "Person"));
    }
}

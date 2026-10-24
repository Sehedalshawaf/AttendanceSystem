using Attendance.Infrastructure.Security;
using Xunit;

namespace Attendance.Tests.Unit;

public class PasswordHasherTests
{
    private readonly IdentityPasswordHasher _hasher = new();

    [Fact]
    public void Hash_And_Verify_CorrectPassword_ReturnsTrue()
    {
        string password = "Test123!";

        string hash = _hasher.Hash(password);

        Assert.True(_hasher.Verify(hash, password));
    }

    [Fact]
    public void Verify_WrongPassword_ReturnsFalse()
    {
        string hash = _hasher.Hash("Test123!");

        bool result = _hasher.Verify(hash, "Wrong123!");

        Assert.False(result);
    }

    [Fact]
    public void Hash_SamePassword_ProducesDifferentHashes()
    {
        string password = "Test123!";

        string firstHash = _hasher.Hash(password);
        string secondHash = _hasher.Hash(password);

        Assert.NotEqual(firstHash, secondHash);
    }
}
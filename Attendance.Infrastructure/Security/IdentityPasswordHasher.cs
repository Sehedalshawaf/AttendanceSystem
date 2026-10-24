using Attendance.Application.Interfaces;
using Attendance.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace Attendance.Infrastructure.Security;

public class IdentityPasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<User> _hasher = new();

    public string Hash(string password)
    {
        return _hasher.HashPassword(new User(), password);
    }

    public bool Verify(string hash, string plain)
    {
        var result = _hasher.VerifyHashedPassword(
            new User(),
            hash,
            plain
        );

        return result != PasswordVerificationResult.Failed;
    }
}
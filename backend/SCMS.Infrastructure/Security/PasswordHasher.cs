using Microsoft.AspNetCore.Identity;
using SCMS.Core.Entities;

namespace SCMS.Infrastructure.Security;

public class PasswordHasher : SCMS.Application.Interfaces.IPasswordHasher
{
    private readonly Microsoft.AspNetCore.Identity.PasswordHasher<User> _hasher = new();

    public string HashPassword(string password)
    {
        if (string.IsNullOrEmpty(password))
        {
            throw new ArgumentException("Password is required.", nameof(password));
        }

        return _hasher.HashPassword(new User(), password);
    }

    public SCMS.Application.Interfaces.PasswordVerificationResult VerifyPassword(string hashedPassword, string providedPassword)
    {
        if (string.IsNullOrEmpty(hashedPassword) || string.IsNullOrEmpty(providedPassword))
        {
            return SCMS.Application.Interfaces.PasswordVerificationResult.Failed;
        }

        var result = _hasher.VerifyHashedPassword(new User(), hashedPassword, providedPassword);
        return result switch
        {
            Microsoft.AspNetCore.Identity.PasswordVerificationResult.Success => SCMS.Application.Interfaces.PasswordVerificationResult.Success,
            Microsoft.AspNetCore.Identity.PasswordVerificationResult.SuccessRehashNeeded => SCMS.Application.Interfaces.PasswordVerificationResult.SuccessRehashNeeded,
            _ => SCMS.Application.Interfaces.PasswordVerificationResult.Failed
        };
    }
}

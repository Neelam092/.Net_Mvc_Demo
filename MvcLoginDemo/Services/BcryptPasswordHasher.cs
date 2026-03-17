using System;
using BCrypt.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using MvcLoginDemo.Models;

namespace MvcLoginDemo.Services
{
    public class BcryptPasswordHasher : IPasswordHasher<User>
    {
        private const string BcryptPrefix = "$2";
        private const string IdentityPrefix = "AQAAAA";
        private readonly PasswordHasher<User> _pbkdf2Hasher;

        public BcryptPasswordHasher(IOptions<PasswordHasherOptions>? optionsAccessor = null)
        {
            _pbkdf2Hasher = new PasswordHasher<User>(optionsAccessor);
        }

        public string HashPassword(User user, string password)
        {
            return BCrypt.Net.BCrypt.HashPassword(password);
        }

        public PasswordVerificationResult VerifyHashedPassword(User user, string hashedPassword, string providedPassword)
        {
            if (string.IsNullOrEmpty(hashedPassword))
            {
                return PasswordVerificationResult.Failed;
            }

            if (hashedPassword.StartsWith(BcryptPrefix, StringComparison.Ordinal))
            {
                return BCrypt.Net.BCrypt.Verify(providedPassword, hashedPassword)
                    ? PasswordVerificationResult.Success
                    : PasswordVerificationResult.Failed;
            }

            if (hashedPassword.StartsWith(IdentityPrefix, StringComparison.Ordinal))
            {
                var result = _pbkdf2Hasher.VerifyHashedPassword(user, hashedPassword, providedPassword);
                return result switch
                {
                    PasswordVerificationResult.Success => PasswordVerificationResult.SuccessRehashNeeded,
                    PasswordVerificationResult.SuccessRehashNeeded => PasswordVerificationResult.SuccessRehashNeeded,
                    _ => PasswordVerificationResult.Failed
                };
            }

            return hashedPassword == providedPassword
                ? PasswordVerificationResult.SuccessRehashNeeded
                : PasswordVerificationResult.Failed;
        }
    }
}

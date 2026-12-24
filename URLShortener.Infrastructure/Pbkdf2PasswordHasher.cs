using System;
using System.Collections.Generic;
using System.Text;
using URLShortener.Application.Interfaces;
using Microsoft.AspNetCore.Identity;
using URLShortener.Domain.Models;

namespace URLShortener.Infrastructure
{
    public class Pbkdf2PasswordHasher : IPasswordHasher
    {
        private readonly PasswordHasher<User> passwordHasher = new();
        public string HashUserPassword(string password)
        {
            return passwordHasher.HashPassword(null!,password);
        }

        public bool VerifyUserPassword(string passwordHash, string password)
        {
            return passwordHasher.VerifyHashedPassword(null!, passwordHash, password) == PasswordVerificationResult.Success;
        }
    }
}

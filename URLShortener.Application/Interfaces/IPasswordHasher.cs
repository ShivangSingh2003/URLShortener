using System;
using System.Collections.Generic;
using System.Text;
using URLShortener.Domain.Models;

namespace URLShortener.Application.Interfaces
{
    public interface IPasswordHasher
    {
        string HashUserPassword(string password);
        bool VerifyUserPassword(string passwordHash, string password);
    }
}

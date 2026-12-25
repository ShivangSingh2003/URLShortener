using System;
using System.Collections.Generic;
using System.Text;
using URLShortener.Domain.Models;

namespace URLShortener.Application.Interfaces
{
    public interface ITokenGenerator
    {
        string GenerateToken(User user, out DateTime? tokeExpiry);
    }
}

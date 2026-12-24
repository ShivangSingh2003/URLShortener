using System;
using System.Collections.Generic;
using System.Text;
using URLShortener.Application.Interfaces;
using URLShortener.Domain.Models;

namespace URLShortener.Infrastructure
{
    public class JwtTokenGenerator : ITokenGenerator
    {
        public string GenerateToken(User user)
        {
            return "Token will be returned";
        }
    }
}

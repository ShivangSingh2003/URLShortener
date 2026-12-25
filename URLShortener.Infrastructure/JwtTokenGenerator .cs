using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using URLShortener.Application.Interfaces;
using URLShortener.Domain.Models;
using JwtRegisteredClaimNames = Microsoft.IdentityModel.JsonWebTokens.JwtRegisteredClaimNames;

namespace URLShortener.Infrastructure
{
    public class JwtTokenGenerator(IOptions<JwtOptions> options) : ITokenGenerator
    {
        JwtOptions _options = options.Value;
        public string GenerateToken(User user, out DateTime? tokenExpiry)
        { 
            Claim[] claims = [
                new Claim (JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim (JwtRegisteredClaimNames.Email, user.EmailId)
            ];
            var identity = new ClaimsIdentity(claims);

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SecretKey)); 
            var signingCreds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = identity,
                Audience = _options.Audience,
                Issuer = _options.Issuer,
                SigningCredentials = signingCreds,
                Expires = DateTime.UtcNow.AddHours(1)

            };

            string token = new JsonWebTokenHandler().CreateToken(tokenDescriptor);
            tokenExpiry = tokenDescriptor.Expires;
            return token;
        }
    }
}

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace URLShortener.Infrastructure
{
    public class JwtOptions
    {
        [Required]
        public required string Issuer { get; init; }
        [Required]
        public required string Audience { get; init; }
        [Required, MinLength(32)]
        public required string SecretKey { get; init; }
    }
}

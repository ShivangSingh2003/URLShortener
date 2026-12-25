using System;
using System.Collections.Generic;
using System.Text;

namespace URLShortener.Infrastructure
{
    public class JwtOptions
    {
        public string Issuer { get; init; }
        public string Audience { get; init; }
        public string SecretKey { get; init; }
    }
}

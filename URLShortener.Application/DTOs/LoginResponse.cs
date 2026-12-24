using System;
using System.Collections.Generic;
using System.Text;

namespace URLShortener.Application.DTOs
{
    public class LoginResponse
    {
        public required string Token { get; set; }
        public required DateTime TokenExpiry { get; set; }
    }
}

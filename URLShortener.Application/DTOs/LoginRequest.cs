using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace URLShortener.Application.DTOs
{
    public class LoginRequest
    {
        [EmailAddress]
        public required string EmailId { get; set; }

        public required string Password { get; set; }
    }
}

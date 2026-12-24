using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace URLShortener.Application.DTOs
{
    public class SignUpRequest
    {
        [EmailAddress]
        public required string EmailId { get; set; }
        public required string Password { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}

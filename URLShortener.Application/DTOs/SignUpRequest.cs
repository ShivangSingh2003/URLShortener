using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace URLShortener.Application.DTOs
{
    public class SignUpRequest
    {
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        public required string EmailId { get; set; }
        public required string Password { get; set; }
    }
}

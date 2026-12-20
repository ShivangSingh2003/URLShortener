using System;
using System.Collections.Generic;
using System.Text;
using URLShortener.Domain.Models;

namespace URLShortener.Application.DTOs
{
    public class CreateShortUrlRequest
    {
        public string LongUrl { get; set; } = string.Empty;

    }
}

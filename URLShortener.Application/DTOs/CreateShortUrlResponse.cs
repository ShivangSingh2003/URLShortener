using System;
using System.Collections.Generic;
using System.Text;

namespace URLShortener.Application.DTOs
{
    public class CreateShortUrlResponse
    {
        public string LongUrl { get; set; } = string.Empty;
        public string ShortUrl { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}

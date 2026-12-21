using System;
using System.Collections.Generic;
using System.Text;

namespace URLShortener.Application.DTOs
{
    public class RedirectRequest
    {
        public string ShortCode { get; set; } = string.Empty;
        public string? Referrer { get; set; }
        public string? UserAgent { get; set; }
    }
}

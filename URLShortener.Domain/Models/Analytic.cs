using System;
using System.Collections.Generic;
using System.Text;

namespace URLShortener.Domain.Models
{
    public class Analytic
    {
        public long Id { get; set; }
        public required long UrlId { get; set; }
        public Url Url { get; set; } = null!;
        public string? UserAgent { get; set; }
        public string? Referrer { get; set; }
        public required DateTime ClickedAt { get; set; }
        
    }
}

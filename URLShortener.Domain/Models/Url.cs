using System;
using System.Collections.Generic;
using System.Text;

namespace URLShortener.Domain.Models
{
    public class Url
    {
        public long Id { get; set; }
        public required string LongUrl { get; set; }
        public required string ShortCode { get; set; }
        public required DateTime CreatedAt { get; set; }
        public int? UserId { get; set; }
        public User? CreatedBy { get; set; }
        public IReadOnlyList<Analytic> Analytics { get; set; } = new List<Analytic>();
    }
}

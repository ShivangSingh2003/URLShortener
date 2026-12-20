using System;
using System.Collections.Generic;
using System.Text;

namespace URLShortener.Domain.Models
{
    public class User
    {
        public int Id { get; set; }
        public required string EmailId { get; set; }
        public required string PasswordHash { get; set; }
        public required DateTime CreatedAt { get; set; }
        public IReadOnlyList<Url> Urls { get; set; } = new List<Url>();
    }
}

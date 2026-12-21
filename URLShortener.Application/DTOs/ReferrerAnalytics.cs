using System;
using System.Collections.Generic;
using System.Text;

namespace URLShortener.Application.DTOs
{
    public class ReferrerAnalytics
    {
        public string Referrer { get; set; } = string.Empty;
        public int TotalClicksForReferrer { get; set; }
    }
}

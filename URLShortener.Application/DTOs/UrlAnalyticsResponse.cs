using System;
using System.Collections.Generic;
using System.Text;

namespace URLShortener.Application.DTOs
{
    public class UrlAnalyticsResponse
    {
        public string LongUrl { get; set; } = string.Empty;
        public string ShortUrl { get; set; } = string.Empty;
        public int TotalClicksForUrl { get; set; }
        public List<ReferrerAnalytics> ReferrersInfo { get; set; } = new List<ReferrerAnalytics>();
        public List<DateAnalytics> ClicksOverTime { get; set; } = new List<DateAnalytics>();
    }
}
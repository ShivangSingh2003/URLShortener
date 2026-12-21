using System;
using System.Collections.Generic;
using System.Text;

namespace URLShortener.Application.DTOs
{
    public class DateAnalytics
    {
        public DateOnly Date { get; set; }
        public int TotalClicksForDate { get; set; }
    }
}

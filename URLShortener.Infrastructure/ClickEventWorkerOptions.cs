using System;
using System.Collections.Generic;
using System.Text;
using System.ComponentModel.DataAnnotations;

namespace URLShortener.Infrastructure
{
        public class ClickEventWorkerOptions
        {
            public const string SectionName = "ClickEventWorker";

            [Range(1, 16)]
            public int ConsumerCount { get; set; } = 2;

            [Range(1, 5000)]
            public int BatchSize { get; set; } = 500;
        }
}

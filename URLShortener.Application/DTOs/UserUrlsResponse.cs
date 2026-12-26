using System;
using System.Collections.Generic;
using System.Text;

namespace URLShortener.Application.DTOs
{
    public class UserUrlsResponse
    {
        public List<UrlInfo> UserOwnedUrls { get; set; } = new List<UrlInfo>();
    }
}

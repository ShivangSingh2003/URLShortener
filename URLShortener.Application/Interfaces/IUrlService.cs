using System;
using System.Collections.Generic;
using System.Text;
using URLShortener.Application.DTOs;
using URLShortener.Domain.Models;

namespace URLShortener.Application.Interfaces
{
    public interface IUrlService
    {
        Task<CreateShortUrlResponse> CreateAsync(CreateShortUrlRequest request, int? userId, CancellationToken cancellationToken = default);
        Task<string?> ResolveAsync(RedirectRequest request, CancellationToken cancellationToken = default);
        Task<UrlAnalyticsResponse?> GetUrlAnalyticsAsync(string shortCode, int userId, CancellationToken cancellationToken = default);
        Task<UserUrlsResponse> GetUserUrlsAsync(int userId, CancellationToken cancellationToken = default);
    }
}

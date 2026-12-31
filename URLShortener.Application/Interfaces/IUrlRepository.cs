using System;
using System.Collections.Generic;
using System.Text;
using URLShortener.Application.DTOs;
using URLShortener.Domain.Models;

namespace URLShortener.Application.Interfaces
{
    public interface IUrlRepository
    {
        Task AddShortUrlAsync(Url urlData, CancellationToken cancellationToken = default);

        Task<Url?> GetUrlByShortCodeAsync(string shortCode, CancellationToken cancellationToken = default);
        Task<List<ReferrerAnalytics>> GetReferrerAnalyticsAsync(string shortCode, CancellationToken cancellationToken = default);
        Task<List<DateAnalytics>> GetDateAnalyticsAsync(string shortCode, CancellationToken cancellationToken = default);
        Task AddAnalyticsAsync(Analytic analytics, CancellationToken cancellationToken = default);
        Task AddAnalyticsBatchAsync(IReadOnlyCollection<Analytic> analytics, CancellationToken cancellationToken = default);
        Task<List<Url>> GetUrlsByUserIdAsync(int userId, CancellationToken cancellationToken = default);
    }
}

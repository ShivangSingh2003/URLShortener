using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;
using URLShortener.Application.DTOs;
using URLShortener.Application.Interfaces;
using URLShortener.Domain.Models;
using URLShortener.Infrastructure.Persistence.Context;

namespace URLShortener.Infrastructure.Persistence.Repositories
{
    public class UrlRepository(AppDbContext context) : IUrlRepository
    {
        private readonly AppDbContext _context = context;
        
        public async Task AddShortUrlAsync(Url urlData, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(urlData);
            await _context.Urls.AddAsync(urlData, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<Url?> GetUrlByShortCodeAsync(string shortCode, CancellationToken cancellationToken = default)
        {
            return await _context.Urls
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.ShortCode == shortCode, cancellationToken);
        }

        public async Task<List<ReferrerAnalytics>> GetReferrerAnalyticsAsync(string shortCode, CancellationToken cancellationToken = default)
        {
            return await _context.Analytics
                .Where(a => a.Url.ShortCode == shortCode)
                .GroupBy(a => a.Referrer)
                .Select(g => new ReferrerAnalytics
                {
                    Referrer = g.Key ?? "Direct / unknown",
                    TotalClicksForReferrer = g.Count()
                })
                .OrderByDescending(r => r.TotalClicksForReferrer)
                .ToListAsync(cancellationToken);
        }

        public async Task<List<DateAnalytics>> GetDateAnalyticsAsync(string shortCode, CancellationToken cancellationToken = default)
        {
            var groupedAnalytics = await _context.Analytics
                .Where(a => a.Url.ShortCode == shortCode)
                .GroupBy(a => a.ClickedAt.Date)
                .OrderBy(a => a.Key)
                .Select(g => new
                {
                    Date = g.Key,
                    TotalClicksForDate = g.Count()
                })
                .ToListAsync(cancellationToken);

            return groupedAnalytics
                .Select(g => new DateAnalytics
                {
                    Date = DateOnly.FromDateTime(g.Date),
                    TotalClicksForDate = g.TotalClicksForDate
                })
                .ToList();
        }

        public async Task AddAnalyticsAsync(Analytic analytics, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(analytics);
            await _context.Analytics.AddAsync(analytics, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task AddAnalyticsBatchAsync(IReadOnlyCollection<Analytic> analytics, CancellationToken cancellationToken = default)
        {
            _context.Analytics.AddRange(analytics);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<List<Url>> GetUrlsByUserIdAsync(int userId, CancellationToken cancellationToken = default)
        {
            var userUrls = await _context.Urls.AsNoTracking().
                Where(u => u.UserId == userId)
                .OrderByDescending(u => u.CreatedAt)
                .ToListAsync(cancellationToken);
            return userUrls;
        }
    }
}

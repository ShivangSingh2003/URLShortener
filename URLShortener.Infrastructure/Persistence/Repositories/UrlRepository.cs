using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;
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
    }
}

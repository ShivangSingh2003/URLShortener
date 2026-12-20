using System;
using System.Collections.Generic;
using System.Text;
using URLShortener.Domain.Models;

namespace URLShortener.Application.Interfaces
{
    public interface IUrlRepository
    {
        Task AddShortUrlAsync(Url urlData, CancellationToken cancellationToken = default);

        Task<Url?> GetUrlByShortCodeAsync(string shortCode, CancellationToken cancellationToken = default); 
    }
}

using Microsoft.Extensions.Options;
using URLShortener.Application.DTOs;
using URLShortener.Application.Exceptions;
using URLShortener.Application.Interfaces;
using URLShortener.Domain.Models;
namespace URLShortener.Application.Services
{
    public class UrlService(IIdGenerator idGenerator, IUrlRepository urlRepository, IOptions<ShortUrlOptions> options) : IUrlService
    {
        public async Task<CreateShortUrlResponse> CreateAsync(CreateShortUrlRequest request, CancellationToken cancellationToken = default)
        {
            if(request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }
            string longUrl = request.LongUrl;
            var uriResult = Uri.TryCreate(longUrl, UriKind.Absolute, out Uri? validatedUri) &&
                            (validatedUri.Scheme == Uri.UriSchemeHttp || validatedUri.Scheme == Uri.UriSchemeHttps);
            if (!uriResult || longUrl.Length > 2048)
            {
                throw new InvalidUrlException("Invalid URL format.");
            }
            long uniqueId = idGenerator.GenerateNextId();
            string shortCode = Base62.Encode(uniqueId);

            Url urlData = new Url
            {
                Id = uniqueId,
                LongUrl = longUrl,
                ShortCode = shortCode,
                CreatedAt = DateTime.UtcNow
            };

            await urlRepository.AddShortUrlAsync(urlData, cancellationToken);

            var shortUrl = $"{options.Value.BaseUrl.TrimEnd('/')}/{shortCode}";
            var response = new CreateShortUrlResponse
            {
                LongUrl = longUrl,
                ShortUrl = shortUrl,
                CreatedAt = urlData.CreatedAt
            };
            return response;
        }

        public async Task<string?> ResolveAsync(string shortCode, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(shortCode, nameof(shortCode));
            Url? urlRecord = await urlRepository.GetUrlByShortCodeAsync(shortCode, cancellationToken);
            return urlRecord?.LongUrl;
        }
    }
}

using Microsoft.Extensions.Options;
using URLShortener.Application.DTOs;
using URLShortener.Application.Exceptions;
using URLShortener.Application.Interfaces;
using URLShortener.Domain.Models;
namespace URLShortener.Application.Services
{
    public class UrlService(IIdGenerator idGenerator, IClickEventQueue clickEventQueue, IUrlRepository urlRepository, IOptions<ShortUrlOptions> options) : IUrlService
    {
        public async Task<CreateShortUrlResponse> CreateAsync(CreateShortUrlRequest request, int? userId, CancellationToken cancellationToken = default)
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
                CreatedAt = DateTime.UtcNow,
                UserId = userId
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

        public async Task<UrlAnalyticsResponse?> GetUrlAnalyticsAsync(string shortCode, int userId, CancellationToken cancellationToken = default)
        {
            var urlRecord = await urlRepository.GetUrlByShortCodeAsync(shortCode, cancellationToken);
            if(urlRecord == null || urlRecord.UserId != userId)
            {
                return null;
            }
            var referrersInfo = await urlRepository.GetReferrerAnalyticsAsync(shortCode, cancellationToken);
            var clicksOverTime = await urlRepository.GetDateAnalyticsAsync(shortCode, cancellationToken);
            var shortUrl = $"{options.Value.BaseUrl.TrimEnd('/')}/{shortCode}";
            int totalClicksForUrl = clicksOverTime.Sum(c => c.TotalClicksForDate);
            var response = new UrlAnalyticsResponse
            {
                LongUrl = urlRecord.LongUrl,
                ShortUrl = shortUrl,
                TotalClicksForUrl = totalClicksForUrl,
                ReferrersInfo = referrersInfo,
                ClicksOverTime = clicksOverTime
            };
            return response;
        }

        public async Task<UserUrlsResponse> GetUserUrlsAsync(int userId, CancellationToken cancellationToken = default)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(userId, nameof(userId));
            var urlList = await urlRepository.GetUrlsByUserIdAsync(userId, cancellationToken);

            List<UrlInfo> userOwnedUrls = new List<UrlInfo>();
            foreach (var url in urlList)
            {
                var urlInfo = new UrlInfo
                {
                    LongUrl = url.LongUrl,
                    ShortUrl = $"{options.Value.BaseUrl.TrimEnd('/')}/{url.ShortCode}",
                    ShortCode = url.ShortCode,
                    CreatedAt = url.CreatedAt
                };
                userOwnedUrls.Add(urlInfo);
            }
            UserUrlsResponse userUrlsResponse = new UserUrlsResponse
            {
                UserOwnedUrls = userOwnedUrls
            };
            return userUrlsResponse;
        }

        public async Task<string?> ResolveAsync(RedirectRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(request.ShortCode, nameof(request.ShortCode));
            Url? urlRecord = await urlRepository.GetUrlByShortCodeAsync(request.ShortCode, cancellationToken);
            if(urlRecord != null)
            {
                Analytic urlAnalytic = new Analytic
                {
                    UrlId = urlRecord.Id,
                    Referrer = request.Referrer,
                    UserAgent = request.UserAgent,
                    ClickedAt = DateTime.UtcNow
                };
                clickEventQueue.TryEnqueue(urlAnalytic);
            }
            
            return urlRecord?.LongUrl;
        }
    }
}
